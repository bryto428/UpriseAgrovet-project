Imports Microsoft.Data.Sqlite
Imports System.Text

Public Class CartLine
    Public Property ProductId As Integer
    Public Property Qty As Integer
End Class

Public Class SaleResult
    Public Property Success As Boolean
    Public Property Message As String = ""
    Public Property SaleId As Integer
End Class

Friend Class BatchAllocation
    Public Property BatchId As Integer
    Public Property Qty As Integer
    Public Property UnitPrice As Decimal
    Public Property UnitCost As Decimal
End Class

Module SaleService

    ' Runs a command inside the sale's transaction
    Private Function NewCmd(conn As SqliteConnection, tx As SqliteTransaction, sql As String,
                            ParamArray params() As SqliteParameter) As SqliteCommand
        Dim c = conn.CreateCommand()
        c.Transaction = tx
        c.CommandText = sql
        For Each prm In params
            c.Parameters.Add(prm)
        Next
        Return c
    End Function

    ' Products for the sales screen. No buying price here, and only sellable (unexpired) stock is counted.
    Public Function SearchProducts(term As String) As DataTable
        Return GetTable(
            "SELECT p.product_id AS ID, p.name AS Name, p.unit AS Unit, p.selling_price AS Price, " &
            "COALESCE((SELECT SUM(b.qty_remaining) FROM batches b WHERE b.product_id = p.product_id " &
            "AND b.expiry_date > date('now')), 0) AS InStock " &
            "FROM products p WHERE p.name LIKE @t ORDER BY p.name LIMIT 100",
            Param("@t", "%" & If(term, "").Trim() & "%"))
    End Function

    ' Completes a sale as ONE transaction: either everything is saved or nothing is.
    ' Prices, costs and stock are re-read from the database here, never trusted from the screen.
    Public Function CompleteSale(lines As List(Of CartLine), paymentType As String, farmerId As Integer) As SaleResult
        Dim result As New SaleResult()

        If lines Is Nothing OrElse lines.Count = 0 Then
            result.Message = "The cart is empty."
            Return result
        End If
        If paymentType <> "Cash" AndAlso paymentType <> "MPesa" AndAlso paymentType <> "Credit" Then
            result.Message = "Choose a payment method."
            Return result
        End If
        If paymentType = "Credit" AndAlso farmerId <= 0 Then
            result.Message = "Choose the farmer who is buying on credit."
            Return result
        End If

        ' Merge repeated products into one quantity each
        Dim wanted As New Dictionary(Of Integer, Integer)
        For Each ln In lines
            If ln.Qty <= 0 Then
                result.Message = "Quantities must be at least 1."
                Return result
            End If
            If wanted.ContainsKey(ln.ProductId) Then
                wanted(ln.ProductId) += ln.Qty
            Else
                wanted(ln.ProductId) = ln.Qty
            End If
        Next

        Try
            Using conn = GetConnection()
                Using tx = conn.BeginTransaction()
                    Dim total As Decimal = 0D
                    Dim allocs As New List(Of BatchAllocation)

                    ' ---- 1. Work out which batches each product comes from (oldest expiry first) ----
                    For Each pair In wanted
                        Dim productName As String = ""
                        Dim price As Decimal = 0D
                        Dim cost As Decimal = 0D

                        Using c = NewCmd(conn, tx,
                            "SELECT name, selling_price, buying_price FROM products WHERE product_id = @p",
                            Param("@p", pair.Key))
                            Using r = c.ExecuteReader()
                                If Not r.Read() Then
                                    result.Message = "A product in the cart no longer exists."
                                    Return result
                                End If
                                productName = r.GetString(0)
                                price = Convert.ToDecimal(r.GetDouble(1))
                                cost = Convert.ToDecimal(r.GetDouble(2))
                            End Using
                        End Using

                        Dim need As Integer = pair.Value
                        Dim available As Integer = 0

                        ' Expired batches are excluded here: this is the expiry block
                        Using c = NewCmd(conn, tx,
                            "SELECT batch_id, qty_remaining FROM batches WHERE product_id = @p AND qty_remaining > 0 " &
                            "AND expiry_date > date('now') ORDER BY expiry_date, batch_id",
                            Param("@p", pair.Key))
                            Using r = c.ExecuteReader()
                                While r.Read()
                                    Dim batchId = r.GetInt32(0)
                                    Dim qtyHere = r.GetInt32(1)
                                    available += qtyHere
                                    If need > 0 Then
                                        Dim take = Math.Min(need, qtyHere)
                                        allocs.Add(New BatchAllocation With {
                                            .BatchId = batchId, .Qty = take, .UnitPrice = price, .UnitCost = cost})
                                        need -= take
                                    End If
                                End While
                            End Using
                        End Using

                        If need > 0 Then
                            result.Message = $"Not enough sellable stock for {productName}: only {available} available " &
                                             "(expired stock cannot be sold)."
                            Return result
                        End If

                        total += Math.Round(price * pair.Value, 2)
                    Next

                    ' ---- 2. Credit limit check ----
                    If paymentType = "Credit" Then
                        Dim limit As Decimal = 0D
                        Using c = NewCmd(conn, tx, "SELECT credit_limit FROM farmers WHERE farmer_id = @f",
                                         Param("@f", farmerId))
                            Dim o = c.ExecuteScalar()
                            If o Is Nothing Then
                                result.Message = "Farmer not found."
                                Return result
                            End If
                            limit = Convert.ToDecimal(o)
                        End Using

                        Dim balance As Decimal = 0D
                        Using c = NewCmd(conn, tx,
                            "SELECT COALESCE(SUM(CASE entry_type WHEN 'Charge' THEN amount ELSE -amount END), 0) " &
                            "FROM credit_ledger WHERE farmer_id = @f", Param("@f", farmerId))
                            balance = Math.Round(Convert.ToDecimal(c.ExecuteScalar()), 2)
                        End Using

                        If balance + total > limit Then
                            result.Message = $"Credit limit exceeded. Balance KES {balance:N2}, this sale KES {total:N2}, limit KES {limit:N2}."
                            Return result
                        End If
                    End If

                    ' ---- 3. Save the sale ----
                    Dim saleId As Integer
                    Using c = NewCmd(conn, tx,
                        "INSERT INTO sales (user_id, farmer_id, payment_type, total) VALUES (@u, @f, @p, @t)",
                        Param("@u", AppSession.CurrentUserId),
                        Param("@f", If(paymentType = "Credit", CObj(farmerId), Nothing)),
                        Param("@p", paymentType),
                        Param("@t", CDbl(total)))
                        c.ExecuteNonQuery()
                    End Using
                    Using c = NewCmd(conn, tx, "SELECT last_insert_rowid()")
                        saleId = Convert.ToInt32(c.ExecuteScalar())
                    End Using

                    For Each a In allocs
                        ' The "qty_remaining >= @q" guard stops stock going negative if two sales collide
                        Using c = NewCmd(conn, tx,
                            "UPDATE batches SET qty_remaining = qty_remaining - @q " &
                            "WHERE batch_id = @b AND qty_remaining >= @q",
                            Param("@q", a.Qty), Param("@b", a.BatchId))
                            If c.ExecuteNonQuery() <> 1 Then
                                result.Message = "Stock changed while completing the sale. Please try again."
                                Return result
                            End If
                        End Using

                        Using c = NewCmd(conn, tx,
                            "INSERT INTO sale_items (sale_id, batch_id, qty, unit_price, unit_cost) " &
                            "VALUES (@s, @b, @q, @p, @c)",
                            Param("@s", saleId), Param("@b", a.BatchId), Param("@q", a.Qty),
                            Param("@p", CDbl(a.UnitPrice)), Param("@c", CDbl(a.UnitCost)))
                            c.ExecuteNonQuery()
                        End Using
                    Next

                    If paymentType = "Credit" Then
                        Using c = NewCmd(conn, tx,
                            "INSERT INTO credit_ledger (farmer_id, sale_id, entry_type, amount, user_id) " &
                            "VALUES (@f, @s, 'Charge', @a, @u)",
                            Param("@f", farmerId), Param("@s", saleId), Param("@a", CDbl(total)),
                            Param("@u", AppSession.CurrentUserId))
                            c.ExecuteNonQuery()
                        End Using
                    End If

                    ' The audit row goes through the SAME connection, so it is saved or cancelled together with the sale
                    Using c = NewCmd(conn, tx,
                        "INSERT INTO audit_log (user_id, action, details) VALUES (@u, 'SALE', @d)",
                        Param("@u", AppSession.CurrentUserId),
                        Param("@d", $"Sale #{saleId}, {paymentType}, KES {total:N2}"))
                        c.ExecuteNonQuery()
                    End Using

                    tx.Commit()
                    result.Success = True
                    result.SaleId = saleId
                End Using
            End Using
        Catch ex As Exception
            result.Success = False
            result.Message = "Sale failed: " & ex.Message
        End Try

        Return result
    End Function

    ' ---------- Receipt ----------

    Private Function Center(text As String, width As Integer) As String
        If text.Length >= width Then Return text
        Return New String(" "c, (width - text.Length) \ 2) & text
    End Function

    Public Function BuildReceipt(saleId As Integer) As String
        Dim head = GetTable(
            "SELECT s.sale_date AS sdate, s.payment_type AS pay, s.total AS total, u.username AS cashier, " &
            "f.farmer_id AS fid, f.name AS fname " &
            "FROM sales s JOIN users u ON u.user_id = s.user_id " &
            "LEFT JOIN farmers f ON f.farmer_id = s.farmer_id WHERE s.sale_id = @id",
            Param("@id", saleId))
        If head.Rows.Count = 0 Then Return "Receipt not found."
        Dim h = head.Rows(0)

        Dim items = GetTable(
            "SELECT p.name AS pname, SUM(si.qty) AS qty, si.unit_price AS price, p.usage_instructions AS usage " &
            "FROM sale_items si JOIN batches b ON b.batch_id = si.batch_id " &
            "JOIN products p ON p.product_id = b.product_id " &
            "WHERE si.sale_id = @id GROUP BY p.product_id, si.unit_price ORDER BY p.name",
            Param("@id", saleId))

        Const W As Integer = 42
        Dim sb As New StringBuilder()
        sb.AppendLine(Center("UPRISE AGROVET", W))
        sb.AppendLine(Center("Receipt #" & saleId, W))
        sb.AppendLine("Date: " & Convert.ToString(h("sdate")))
        sb.AppendLine("Served by: " & Convert.ToString(h("cashier")))
        If IsDBNull(h("fname")) Then
            sb.AppendLine("Customer: Walk-in")
        Else
            sb.AppendLine("Customer: " & Convert.ToString(h("fname")))
        End If
        sb.AppendLine(New String("-"c, W))
        sb.AppendLine("Item".PadRight(20) & "Qty".PadLeft(5) & "Price".PadLeft(8) & "Total".PadLeft(9))

        Dim usageNotes As New List(Of String)
        For Each r As DataRow In items.Rows
            Dim itemName = Convert.ToString(r("pname"))
            Dim qty = Convert.ToInt32(r("qty"))
            Dim price = Convert.ToDecimal(r("price"))
            Dim lineTotal = price * qty

            Dim shortName = If(itemName.Length > 20, itemName.Substring(0, 20), itemName)
            sb.AppendLine(shortName.PadRight(20) & qty.ToString().PadLeft(5) &
                          price.ToString("N2").PadLeft(8) & lineTotal.ToString("N2").PadLeft(9))

            Dim howTo = Convert.ToString(r("usage"))
            If Not String.IsNullOrWhiteSpace(howTo) Then
                usageNotes.Add(itemName & ": " & howTo.Trim())
            End If
        Next

        sb.AppendLine(New String("-"c, W))
        sb.AppendLine("TOTAL (KES)".PadRight(W - 12) & Convert.ToDecimal(h("total")).ToString("N2").PadLeft(12))
        sb.AppendLine("Paid by: " & Convert.ToString(h("pay")))
        If Convert.ToString(h("pay")) = "Credit" Then
            sb.AppendLine("Farmer balance now: KES " &
                          FarmerService.GetBalance(Convert.ToInt32(h("fid"))).ToString("N2"))
        End If

        If usageNotes.Count > 0 Then
            sb.AppendLine(New String("-"c, W))
            sb.AppendLine("HOW TO USE")
            For Each note In usageNotes
                sb.AppendLine(note)
            Next
        End If

        sb.AppendLine(New String("-"c, W))
        sb.AppendLine(Center("Thank you for shopping with us!", W))
        Return sb.ToString()
    End Function

End Module