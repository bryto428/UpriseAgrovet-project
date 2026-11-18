Imports System.Globalization

Module StockService

    ' ---------- Reading ----------

    ' Cashiers do not get the buying price (Admin sees cost and profit only)
    Public Function GetProducts(includeCost As Boolean) As DataTable
        Dim cost As String = If(includeCost, "p.buying_price AS BuyPrice, ", "")
        Return GetTable(
            "SELECT p.product_id AS ID, p.name AS Name, p.category AS Category, p.unit AS Unit, " &
            cost &
            "p.selling_price AS SellPrice, p.reorder_level AS Reorder, " &
            "COALESCE((SELECT SUM(b.qty_remaining) FROM batches b " &
            "WHERE b.product_id = p.product_id AND b.expiry_date > date('now')), 0) AS InStock, " &
            "p.usage_instructions AS Usage " &
            "FROM products p ORDER BY p.name")
    End Function

    Public Function GetProductList() As DataTable
        Return GetTable("SELECT product_id AS ID, name AS Name FROM products ORDER BY name")
    End Function

    Public Function GetRecentBatches() As DataTable
        Return GetTable(
            "SELECT b.batch_id AS BatchID, p.name AS Product, b.batch_no AS BatchNo, " &
            "b.expiry_date AS Expiry, b.qty_received AS Received, b.qty_remaining AS Remaining, " &
            "b.received_on AS ReceivedOn " &
            "FROM batches b JOIN products p ON p.product_id = b.product_id " &
            "ORDER BY b.batch_id DESC LIMIT 50")
    End Function

    ' Expired (or expiring today) with stock still on the shelf
    Public Function GetExpiredBatches() As DataTable
        Return GetTable(
            "SELECT b.batch_id AS BatchID, p.name AS Product, b.batch_no AS BatchNo, " &
            "b.expiry_date AS Expiry, b.qty_remaining AS Qty " &
            "FROM batches b JOIN products p ON p.product_id = b.product_id " &
            "WHERE b.qty_remaining > 0 AND b.expiry_date <= date('now') " &
            "ORDER BY b.expiry_date")
    End Function

    ' Expiring within the next 30 days
    Public Function GetNearExpiry() As DataTable
        Return GetTable(
            "SELECT p.name AS Product, b.batch_no AS BatchNo, b.expiry_date AS Expiry, " &
            "CAST(julianday(b.expiry_date) - julianday(date('now')) AS INTEGER) AS DaysLeft, " &
            "b.qty_remaining AS Qty " &
            "FROM batches b JOIN products p ON p.product_id = b.product_id " &
            "WHERE b.qty_remaining > 0 AND b.expiry_date > date('now') " &
            "AND b.expiry_date <= date('now', '+30 days') " &
            "ORDER BY b.expiry_date")
    End Function

    ' Sellable stock at or below the reorder level
    Public Function GetLowStock() As DataTable
        Return GetTable(
            "SELECT * FROM (" &
            "SELECT p.name AS Product, p.reorder_level AS Reorder, " &
            "COALESCE((SELECT SUM(b.qty_remaining) FROM batches b " &
            "WHERE b.product_id = p.product_id AND b.expiry_date > date('now')), 0) AS InStock " &
            "FROM products p) " &
            "WHERE InStock <= Reorder ORDER BY InStock")
    End Function

    Public Function CountExpiredBatches() As Integer
        Return Convert.ToInt32(ExecuteScalar(
            "SELECT COUNT(*) FROM batches WHERE qty_remaining > 0 AND expiry_date <= date('now')"))
    End Function

    Public Function CountNearExpiry() As Integer
        Return Convert.ToInt32(ExecuteScalar(
            "SELECT COUNT(*) FROM batches WHERE qty_remaining > 0 AND expiry_date > date('now') " &
            "AND expiry_date <= date('now', '+30 days')"))
    End Function

    Public Function CountLowStock() As Integer
        Return GetLowStock().Rows.Count
    End Function

    ' ---------- Writing (each returns "" on success, otherwise the problem) ----------

    Private Function ValidateProduct(name As String, buy As Decimal, sell As Decimal) As String
        If String.IsNullOrWhiteSpace(name) Then Return "Enter the product name."
        If sell <= 0 Then Return "Enter a selling price."
        If sell < buy Then Return "Selling price is below the buying price."
        Return ""
    End Function

    Public Function AddProduct(name As String, category As String, unit As String,
                               buy As Decimal, sell As Decimal, reorder As Integer,
                               usage As String) As String
        name = If(name, "").Trim()
        Dim problem = ValidateProduct(name, buy, sell)
        If problem <> "" Then Return problem

        Dim exists = Convert.ToInt32(ExecuteScalar(
            "SELECT COUNT(*) FROM products WHERE LOWER(name) = LOWER(@n)", Param("@n", name)))
        If exists > 0 Then Return "A product with that name already exists."

        ExecuteNonQuery(
            "INSERT INTO products (name, category, unit, buying_price, selling_price, reorder_level, usage_instructions) " &
            "VALUES (@n, @c, @u, @b, @s, @r, @i)",
            Param("@n", name), Param("@c", category), Param("@u", unit),
            Param("@b", CDbl(buy)), Param("@s", CDbl(sell)), Param("@r", reorder), Param("@i", usage))

        Audit.Write(AppSession.CurrentUserId, "PRODUCT_ADDED", name)
        Return ""
    End Function

    Public Function UpdateProduct(productId As Integer, name As String, category As String, unit As String,
                                  buy As Decimal, sell As Decimal, reorder As Integer,
                                  usage As String) As String
        If productId <= 0 Then Return "Select a product in the list first."
        name = If(name, "").Trim()
        Dim problem = ValidateProduct(name, buy, sell)
        If problem <> "" Then Return problem

        Dim old = GetTable("SELECT buying_price, selling_price FROM products WHERE product_id = @id",
                           Param("@id", productId))
        If old.Rows.Count = 0 Then Return "Product not found."
        Dim oldBuy = Convert.ToDecimal(old.Rows(0)("buying_price"))
        Dim oldSell = Convert.ToDecimal(old.Rows(0)("selling_price"))

        Dim clash = Convert.ToInt32(ExecuteScalar(
            "SELECT COUNT(*) FROM products WHERE LOWER(name) = LOWER(@n) AND product_id <> @id",
            Param("@n", name), Param("@id", productId)))
        If clash > 0 Then Return "Another product already has that name."

        ExecuteNonQuery(
            "UPDATE products SET name = @n, category = @c, unit = @u, buying_price = @b, " &
            "selling_price = @s, reorder_level = @r, usage_instructions = @i WHERE product_id = @id",
            Param("@n", name), Param("@c", category), Param("@u", unit),
            Param("@b", CDbl(buy)), Param("@s", CDbl(sell)), Param("@r", reorder),
            Param("@i", usage), Param("@id", productId))

        ' Price changes are always audited (prevents quiet price tampering)
        If oldBuy <> buy OrElse oldSell <> sell Then
            Audit.Write(AppSession.CurrentUserId, "PRICE_CHANGE",
                        name & ": buy " & oldBuy & " -> " & buy & ", sell " & oldSell & " -> " & sell)
        End If
        Audit.Write(AppSession.CurrentUserId, "PRODUCT_UPDATED", name)
        Return ""
    End Function

    Public Function ReceiveBatch(productId As Integer, batchNo As String,
                                 expiry As Date, qty As Integer) As String
        If productId <= 0 Then Return "Choose a product."
        If qty <= 0 Then Return "Quantity must be at least 1."
        If expiry.Date <= Date.Today Then Return "Expiry date must be in the future."

        ExecuteNonQuery(
            "INSERT INTO batches (product_id, batch_no, expiry_date, qty_received, qty_remaining) " &
            "VALUES (@p, @b, @e, @q, @q)",
            Param("@p", productId), Param("@b", batchNo),
            Param("@e", expiry.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
            Param("@q", qty))

        Dim productName = Convert.ToString(ExecuteScalar(
            "SELECT name FROM products WHERE product_id = @p", Param("@p", productId)))
        Audit.Write(AppSession.CurrentUserId, "STOCK_RECEIVED",
                    productName & ", batch " & batchNo & ", qty " & qty &
                    ", expiry " & expiry.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
        Return ""
    End Function

    ' Removes remaining stock of a batch (disposal of expired goods)
    Public Function WriteOffBatch(batchId As Integer) As String
        Dim dt = GetTable(
            "SELECT p.name AS pname, b.batch_no AS bno, b.qty_remaining AS qty, b.expiry_date AS expiry " &
            "FROM batches b JOIN products p ON p.product_id = b.product_id WHERE b.batch_id = @id",
            Param("@id", batchId))
        If dt.Rows.Count = 0 Then Return "Batch not found."

        Dim pname = Convert.ToString(dt.Rows(0)("pname"))
        Dim bno = Convert.ToString(dt.Rows(0)("bno"))
        Dim qty = Convert.ToString(dt.Rows(0)("qty"))
        Dim expiry = Convert.ToString(dt.Rows(0)("expiry"))

        ExecuteNonQuery("UPDATE batches SET qty_remaining = 0 WHERE batch_id = @id", Param("@id", batchId))
        Audit.Write(AppSession.CurrentUserId, "STOCK_WRITEOFF",
                    pname & ", batch " & bno & ", " & qty & " units, expiry " & expiry)
        Return ""
    End Function

End Module