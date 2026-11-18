Imports System.Text.RegularExpressions

Module FarmerService

    ' Balance = charges minus payments, worked out from the ledger (never stored, so it can't be edited)
    Private Const BalanceExpr As String =
        "ROUND(COALESCE((SELECT SUM(CASE l.entry_type WHEN 'Charge' THEN l.amount ELSE -l.amount END) " &
        "FROM credit_ledger l WHERE l.farmer_id = f.farmer_id), 0), 2)"

    ' Accepts 0712345678, 0712 345 678, +254712345678, 254712345678. Returns "" if invalid.
    Public Function NormalizePhone(phone As String) As String
        Dim p = Regex.Replace(If(phone, ""), "[\s\-]", "")
        If p.StartsWith("+254") Then
            p = "0" & p.Substring(4)
        ElseIf p.StartsWith("254") Then
            p = "0" & p.Substring(3)
        End If
        If Not Regex.IsMatch(p, "^0[17]\d{8}$") Then Return ""
        Return p
    End Function

    Public Function GetFarmers() As DataTable
        Return GetTable(
            "SELECT f.farmer_id AS ID, f.name AS Name, f.phone AS Phone, f.village AS Village, " &
            "f.credit_limit AS CreditLimit, " & BalanceExpr & " AS Balance " &
            "FROM farmers f ORDER BY f.name")
    End Function

    Public Function GetFarmerList() As DataTable
        Return GetTable(
            "SELECT f.farmer_id AS ID, f.name || ' (' || f.phone || ')' AS Name FROM farmers f ORDER BY f.name")
    End Function

    Public Function GetBalance(farmerId As Integer) As Decimal
        Return Math.Round(Convert.ToDecimal(ExecuteScalar(
            "SELECT " & BalanceExpr & " FROM farmers f WHERE f.farmer_id = @id", Param("@id", farmerId))), 2)
    End Function

    Public Function GetLimit(farmerId As Integer) As Decimal
        Return Convert.ToDecimal(ExecuteScalar(
            "SELECT credit_limit FROM farmers WHERE farmer_id = @id", Param("@id", farmerId)))
    End Function

    Public Function GetLedger(farmerId As Integer) As DataTable
        Return GetTable(
            "SELECT l.entry_date AS Date, l.entry_type AS Type, l.amount AS Amount, " &
            "l.sale_id AS Sale, u.username AS RecordedBy " &
            "FROM credit_ledger l JOIN users u ON u.user_id = l.user_id " &
            "WHERE l.farmer_id = @id ORDER BY l.entry_id DESC", Param("@id", farmerId))
    End Function

    Public Function GetDebtors() As DataTable
        Return GetTable(
            "SELECT * FROM (SELECT f.farmer_id AS ID, f.name AS Name, f.phone AS Phone, f.village AS Village, " &
            "f.credit_limit AS CreditLimit, " & BalanceExpr & " AS Balance, " &
            "(SELECT MAX(l2.entry_date) FROM credit_ledger l2 WHERE l2.farmer_id = f.farmer_id " &
            "AND l2.entry_type = 'Payment') AS LastPayment FROM farmers f) " &
            "WHERE Balance > 0 ORDER BY Balance DESC")
    End Function

    Public Function GetTotalOwed() As Decimal
        Return Convert.ToDecimal(ExecuteScalar(
            "SELECT COALESCE(SUM(Balance), 0) FROM (SELECT " & BalanceExpr & " AS Balance FROM farmers f) " &
            "WHERE Balance > 0"))
    End Function

    ' ---------- Writing (each returns "" on success, otherwise the problem) ----------

    ' Only the Admin can give credit: a Cashier can register a farmer, but the limit is forced to 0
    Public Function AddFarmer(name As String, phone As String, village As String, creditLimit As Decimal) As String
        name = If(name, "").Trim()
        If name.Length < 2 Then Return "Enter the farmer's name."

        Dim p = NormalizePhone(phone)
        If p = "" Then Return "Enter a valid Kenyan phone number, e.g. 0712 345 678."
        If creditLimit < 0 Then Return "Credit limit cannot be negative."
        If Not AppSession.IsAdmin Then creditLimit = 0D

        Dim taken = Convert.ToInt32(ExecuteScalar("SELECT COUNT(*) FROM farmers WHERE phone = @p", Param("@p", p)))
        If taken > 0 Then Return "A farmer with that phone number already exists."

        ExecuteNonQuery(
            "INSERT INTO farmers (name, phone, village, credit_limit) VALUES (@n, @p, @v, @l)",
            Param("@n", name), Param("@p", p), Param("@v", If(village, "").Trim()), Param("@l", CDbl(creditLimit)))

        Audit.Write(AppSession.CurrentUserId, "FARMER_ADDED", name & ", " & p)
        Return ""
    End Function

    Public Function UpdateFarmer(farmerId As Integer, name As String, phone As String,
                                 village As String, creditLimit As Decimal) As String
        If Not AppSession.IsAdmin Then Return "Only the Admin can edit farmers or credit limits."
        If farmerId <= 0 Then Return "Select a farmer in the list first."

        name = If(name, "").Trim()
        If name.Length < 2 Then Return "Enter the farmer's name."
        Dim p = NormalizePhone(phone)
        If p = "" Then Return "Enter a valid Kenyan phone number, e.g. 0712 345 678."
        If creditLimit < 0 Then Return "Credit limit cannot be negative."

        Dim clash = Convert.ToInt32(ExecuteScalar(
            "SELECT COUNT(*) FROM farmers WHERE phone = @p AND farmer_id <> @id", Param("@p", p), Param("@id", farmerId)))
        If clash > 0 Then Return "Another farmer already has that phone number."

        Dim oldLimit = GetLimit(farmerId)

        ExecuteNonQuery(
            "UPDATE farmers SET name = @n, phone = @p, village = @v, credit_limit = @l WHERE farmer_id = @id",
            Param("@n", name), Param("@p", p), Param("@v", If(village, "").Trim()),
            Param("@l", CDbl(creditLimit)), Param("@id", farmerId))

        If oldLimit <> creditLimit Then
            Audit.Write(AppSession.CurrentUserId, "CREDIT_LIMIT_CHANGE",
                        name & ": " & oldLimit.ToString("N2") & " -> " & creditLimit.ToString("N2"))
        End If
        Audit.Write(AppSession.CurrentUserId, "FARMER_UPDATED", name)
        Return ""
    End Function

    Public Function RecordPayment(farmerId As Integer, amount As Decimal, method As String) As String
        If farmerId <= 0 Then Return "Choose a farmer."
        amount = Math.Round(amount, 2)
        If amount <= 0 Then Return "Enter the amount paid."

        Dim balance = GetBalance(farmerId)
        If balance <= 0 Then Return "This farmer has no outstanding balance."
        If amount > balance Then Return "Payment is more than the balance (KES " & balance.ToString("N2") & ")."

        ExecuteNonQuery(
            "INSERT INTO credit_ledger (farmer_id, entry_type, amount, user_id) VALUES (@f, 'Payment', @a, @u)",
            Param("@f", farmerId), Param("@a", CDbl(amount)), Param("@u", AppSession.CurrentUserId))

        Audit.Write(AppSession.CurrentUserId, "PAYMENT_RECEIVED",
                    "farmer_id " & farmerId & ", KES " & amount.ToString("N2") & ", " & method)
        Return ""
    End Function

End Module