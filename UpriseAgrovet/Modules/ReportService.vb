Imports System.Globalization

Module ReportService

    Private Function Ymd(d As Date) As String
        Return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
    End Function

    ' Profit and audit data are protected here too, not just hidden on screen
    Private Sub RequireAdmin()
        If Not AppSession.IsAdmin Then
            Throw New UnauthorizedAccessException("This report is for the Admin only.")
        End If
    End Sub

    ' 0 = everyone's sales (Admin). A Cashier only ever sees their own.
    Private Function UserFilter() As Integer
        Return If(AppSession.IsAdmin, 0, AppSession.CurrentUserId)
    End Function

    ' ---------- Daily sales ----------

    Public Function GetDailySales(day As Date) As DataTable
        Return GetTable(
            "SELECT s.sale_id AS Sale, time(s.sale_date) AS Time, u.username AS Cashier, " &
            "COALESCE(f.name, 'Walk-in') AS Customer, s.payment_type AS Payment, s.total AS Total " &
            "FROM sales s JOIN users u ON u.user_id = s.user_id " &
            "LEFT JOIN farmers f ON f.farmer_id = s.farmer_id " &
            "WHERE date(s.sale_date) = @d AND (@u = 0 OR s.user_id = @u) ORDER BY s.sale_id",
            Param("@d", Ymd(day)), Param("@u", UserFilter()))
    End Function

    Public Function GetDailySummary(day As Date) As DataTable
        Return GetTable(
            "SELECT s.payment_type AS Payment, COUNT(*) AS Sales, ROUND(SUM(s.total), 2) AS Total " &
            "FROM sales s WHERE date(s.sale_date) = @d AND (@u = 0 OR s.user_id = @u) " &
            "GROUP BY s.payment_type ORDER BY s.payment_type",
            Param("@d", Ymd(day)), Param("@u", UserFilter()))
    End Function

    ' ---------- Profit (Admin only) ----------
    ' Profit = selling price minus the buying price recorded AT THE TIME OF SALE,
    ' so later price changes never rewrite past profit.

    Public Function GetProfitSummary(fromDate As Date, toDate As Date) As DataTable
        RequireAdmin()
        Return GetTable(
            "SELECT " &
            "COALESCE((SELECT SUM(si.qty * si.unit_price) FROM sale_items si " &
            "JOIN sales s ON s.sale_id = si.sale_id WHERE date(s.sale_date) BETWEEN @a AND @b), 0) AS Revenue, " &
            "COALESCE((SELECT SUM(si.qty * si.unit_cost) FROM sale_items si " &
            "JOIN sales s ON s.sale_id = si.sale_id WHERE date(s.sale_date) BETWEEN @a AND @b), 0) AS Cost, " &
            "COALESCE((SELECT SUM(total) FROM sales WHERE payment_type = 'Credit' " &
            "AND date(sale_date) BETWEEN @a AND @b), 0) AS CreditGiven, " &
            "COALESCE((SELECT SUM(amount) FROM credit_ledger WHERE entry_type = 'Payment' " &
            "AND date(entry_date) BETWEEN @a AND @b), 0) AS DebtPayments",
            Param("@a", Ymd(fromDate)), Param("@b", Ymd(toDate)))
    End Function

    Public Function GetProfitByDay(fromDate As Date, toDate As Date) As DataTable
        RequireAdmin()
        Return GetTable(
            "SELECT date(s.sale_date) AS Day, COUNT(DISTINCT s.sale_id) AS Sales, " &
            "ROUND(SUM(si.qty * si.unit_price), 2) AS Revenue, " &
            "ROUND(SUM(si.qty * si.unit_cost), 2) AS Cost, " &
            "ROUND(SUM(si.qty * (si.unit_price - si.unit_cost)), 2) AS Profit " &
            "FROM sale_items si JOIN sales s ON s.sale_id = si.sale_id " &
            "WHERE date(s.sale_date) BETWEEN @a AND @b GROUP BY date(s.sale_date) ORDER BY Day",
            Param("@a", Ymd(fromDate)), Param("@b", Ymd(toDate)))
    End Function

    Public Function GetProfitByProduct(fromDate As Date, toDate As Date) As DataTable
        RequireAdmin()
        Return GetTable(
            "SELECT p.name AS Product, SUM(si.qty) AS QtySold, " &
            "ROUND(SUM(si.qty * si.unit_price), 2) AS Revenue, " &
            "ROUND(SUM(si.qty * si.unit_cost), 2) AS Cost, " &
            "ROUND(SUM(si.qty * (si.unit_price - si.unit_cost)), 2) AS Profit " &
            "FROM sale_items si JOIN sales s ON s.sale_id = si.sale_id " &
            "JOIN batches b ON b.batch_id = si.batch_id JOIN products p ON p.product_id = b.product_id " &
            "WHERE date(s.sale_date) BETWEEN @a AND @b GROUP BY p.product_id ORDER BY Profit DESC",
            Param("@a", Ymd(fromDate)), Param("@b", Ymd(toDate)))
    End Function

    ' ---------- Expired stock ----------

    Public Function GetExpiredReport() As DataTable
        Dim costColumn As String =
            If(AppSession.IsAdmin, ", ROUND(b.qty_remaining * p.buying_price, 2) AS CostValue", "")
        Return GetTable(
            "SELECT p.name AS Product, b.batch_no AS BatchNo, b.expiry_date AS Expiry, " &
            "CAST(julianday(date('now')) - julianday(b.expiry_date) AS INTEGER) AS DaysExpired, " &
            "b.qty_remaining AS Qty" & costColumn & " " &
            "FROM batches b JOIN products p ON p.product_id = b.product_id " &
            "WHERE b.qty_remaining > 0 AND b.expiry_date <= date('now') ORDER BY b.expiry_date")
    End Function

    Public Function GetExpiredCostValue() As Decimal
        RequireAdmin()
        Return Convert.ToDecimal(ExecuteScalar(
            "SELECT COALESCE(SUM(b.qty_remaining * p.buying_price), 0) FROM batches b " &
            "JOIN products p ON p.product_id = b.product_id " &
            "WHERE b.qty_remaining > 0 AND b.expiry_date <= date('now')"))
    End Function

    Public Function GetDisposals() As DataTable
        Return GetTable(
            "SELECT a.logged_at AS Time, COALESCE(u.username, '(unknown)') AS WrittenOffBy, a.details AS Details " &
            "FROM audit_log a LEFT JOIN users u ON u.user_id = a.user_id " &
            "WHERE a.action = 'STOCK_WRITEOFF' ORDER BY a.log_id DESC LIMIT 100")
    End Function

    ' ---------- Fast-moving products ----------

    Public Function GetFastMoving(days As Integer) As DataTable
        Return GetTable(
            "SELECT p.name AS Product, SUM(si.qty) AS QtySold, " &
            "ROUND(SUM(si.qty * si.unit_price), 2) AS Revenue, " &
            "COALESCE((SELECT SUM(b2.qty_remaining) FROM batches b2 WHERE b2.product_id = p.product_id " &
            "AND b2.expiry_date > date('now')), 0) AS InStock, p.reorder_level AS Reorder " &
            "FROM sale_items si JOIN sales s ON s.sale_id = si.sale_id " &
            "JOIN batches b ON b.batch_id = si.batch_id JOIN products p ON p.product_id = b.product_id " &
            "WHERE date(s.sale_date) >= date('now', @off) GROUP BY p.product_id " &
            "ORDER BY QtySold DESC LIMIT 20",
            Param("@off", "-" & days & " days"))
    End Function

    ' ---------- Audit trail (Admin only) ----------

    Public Function GetAuditActions() As DataTable
        RequireAdmin()
        Return GetTable("SELECT DISTINCT action AS Action FROM audit_log ORDER BY action")
    End Function

    Public Function GetAuditLog(action As String) As DataTable
        RequireAdmin()
        Return GetTable(
            "SELECT a.logged_at AS Time, a.user_id AS UserID, COALESCE(u.username, '(unknown)') AS Username, " &
            "a.action AS Action, a.details AS Details " &
            "FROM audit_log a LEFT JOIN users u ON u.user_id = a.user_id " &
            "WHERE (@a = '' OR a.action = @a) ORDER BY a.log_id DESC LIMIT 300",
            Param("@a", If(action, "")))
    End Function

End Module