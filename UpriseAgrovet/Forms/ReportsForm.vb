Imports System.Globalization
Imports System.IO
Imports System.Text

Public Class ReportsForm
    Inherits Form

    Private ReadOnly tabs As New TabControl() With {.Dock = DockStyle.Fill}
    Private ReadOnly lblExportMsg As New Label()
    Private WithEvents btnExport As New Button()

    ' --- Daily sales ---
    Private ReadOnly dtpDay As New DateTimePicker()
    Private ReadOnly lblDaySummary As New Label()
    Private ReadOnly gridDaily As DataGridView = MakeGrid()

    ' --- Profit (Admin only) ---
    Private ReadOnly dtpFrom As New DateTimePicker()
    Private ReadOnly dtpTo As New DateTimePicker()
    Private ReadOnly lblProfitSummary As New Label()
    Private ReadOnly gridProfitDays As DataGridView = MakeGrid()
    Private ReadOnly gridProfitProducts As DataGridView = MakeGrid()
    Private WithEvents btnShowProfit As New Button()

    ' --- Expired stock ---
    Private ReadOnly lblExpiredInfo As New Label()
    Private ReadOnly gridExpired As DataGridView = MakeGrid()
    Private ReadOnly gridDisposals As DataGridView = MakeGrid()

    ' --- Debtors ---
    Private ReadOnly lblDebtors As New Label()
    Private ReadOnly gridDebtors As DataGridView = MakeGrid()

    ' --- Fast-moving ---
    Private ReadOnly cboPeriod As New ComboBox()
    Private ReadOnly gridFast As DataGridView = MakeGrid()

    ' --- Audit trail (Admin only) ---
    Private ReadOnly cboAction As New ComboBox()
    Private ReadOnly gridAudit As DataGridView = MakeGrid()

    Public Sub New()
        Text = "Reports"
        StartPosition = FormStartPosition.CenterParent
        ClientSize = New Size(1000, 620)
        Controls.Add(tabs)

        BuildDailyTab()
        If AppSession.IsAdmin Then BuildProfitTab()
        BuildExpiredTab()
        BuildDebtorsTab()
        BuildFastTab()
        If AppSession.IsAdmin Then BuildAuditTab()

        Dim bottom As New Panel With {.Dock = DockStyle.Bottom, .Height = 45}
        Controls.Add(bottom)
        btnExport.Text = "Export this tab to CSV"
        btnExport.SetBounds(10, 7, 200, 32)
        lblExportMsg.SetBounds(225, 14, 750, 25)
        bottom.Controls.Add(btnExport)
        bottom.Controls.Add(lblExportMsg)

        LoadDaily()
        LoadProfit()
        LoadExpired()
        LoadDebtors()
        LoadFast()
        LoadAudit()
    End Sub

    ' ================= helpers =================

    Private Shared Function MakeGrid() As DataGridView
        Return New DataGridView With {
            .Dock = DockStyle.Fill,
            .ReadOnly = True,
            .AllowUserToAddRows = False,
            .AllowUserToDeleteRows = False,
            .MultiSelect = False,
            .RowHeadersVisible = False,
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            .BackgroundColor = SystemColors.Window}
    End Function

    Private Shared Sub AddLabel(parent As Control, caption As String, x As Integer, y As Integer)
        parent.Controls.Add(New Label With {.Text = caption, .Left = x, .Top = y, .AutoSize = True})
    End Sub

    Private Shared Sub FormatMoney(grid As DataGridView, ParamArray columnNames() As String)
        For Each n In columnNames
            If grid.Columns.Contains(n) Then grid.Columns(n).DefaultCellStyle.Format = "N2"
        Next
    End Sub

    ' Puts two grids one above the other, each in a titled box
    Private Shared Function TwoGrids(titleTop As String, top As DataGridView,
                                     titleBottom As String, bottom As DataGridView) As TableLayoutPanel
        Dim layout As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 2}
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 50.0F))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 50.0F))

        Dim boxTop As New GroupBox With {.Text = titleTop, .Dock = DockStyle.Fill}
        boxTop.Controls.Add(top)
        Dim boxBottom As New GroupBox With {.Text = titleBottom, .Dock = DockStyle.Fill}
        boxBottom.Controls.Add(bottom)
        layout.Controls.Add(boxTop, 0, 0)
        layout.Controls.Add(boxBottom, 0, 1)
        Return layout
    End Function

    ' ================= Daily sales =================

    Private Sub BuildDailyTab()
        Dim page As New TabPage("Daily Sales")
        page.Tag = gridDaily
        tabs.TabPages.Add(page)
        page.Controls.Add(gridDaily)

        Dim panel As New Panel With {.Dock = DockStyle.Top, .Height = 75}
        page.Controls.Add(panel)

        AddLabel(panel, "Date:", 15, 18)
        dtpDay.SetBounds(60, 14, 150, 25)
        dtpDay.Format = DateTimePickerFormat.Short
        dtpDay.MaxDate = DateTime.Today
        dtpDay.Value = DateTime.Today
        panel.Controls.Add(dtpDay)

        lblDaySummary.SetBounds(235, 8, 740, 60)
        lblDaySummary.Font = New Font("Segoe UI", 10.0F, FontStyle.Bold)
        panel.Controls.Add(lblDaySummary)

        If Not AppSession.IsAdmin Then AddLabel(panel, "(your own sales only)", 15, 48)
        If AppSession.IsAdmin Then AddLabel(panel, "(double-click a sale to see its receipt)", 15, 48)

        AddHandler dtpDay.ValueChanged, AddressOf OnDayChanged
        AddHandler gridDaily.CellDoubleClick, AddressOf OnSaleDoubleClick
    End Sub

    Private Sub OnDayChanged(sender As Object, e As EventArgs)
        LoadDaily()
    End Sub

    Private Sub LoadDaily()
        Dim day = dtpDay.Value.Date
        gridDaily.DataSource = ReportService.GetDailySales(day)
        FormatMoney(gridDaily, "Total")

        Dim summary = ReportService.GetDailySummary(day)
        Dim count As Integer = 0
        Dim total As Decimal = 0D
        Dim parts As New List(Of String)
        For Each r As DataRow In summary.Rows
            count += Convert.ToInt32(r("Sales"))
            Dim t = Convert.ToDecimal(r("Total"))
            total += t
            parts.Add(Convert.ToString(r("Payment")) & " " & t.ToString("N2"))
        Next

        Dim line2 = If(parts.Count = 0, "No sales on this day.", String.Join("   |   ", parts))
        lblDaySummary.Text = $"{count} sale(s), total KES {total:N2}" & Environment.NewLine & line2
    End Sub

    Private Sub OnSaleDoubleClick(sender As Object, e As DataGridViewCellEventArgs)
        If e.RowIndex < 0 Then Return
        Dim saleId = Convert.ToInt32(gridDaily.Rows(e.RowIndex).Cells("Sale").Value)
        Audit.Write(AppSession.CurrentUserId, "RECEIPT_REPRINT", "Sale #" & saleId)
        Using f As New ReceiptForm(SaleService.BuildReceipt(saleId))
            f.ShowDialog(Me)
        End Using
    End Sub

    ' ================= Profit (Admin) =================

    Private Sub BuildProfitTab()
        Dim page As New TabPage("Profit")
        page.Tag = gridProfitProducts
        tabs.TabPages.Add(page)

        page.Controls.Add(TwoGrids("Profit by day", gridProfitDays, "Profit by product", gridProfitProducts))

        Dim panel As New Panel With {.Dock = DockStyle.Top, .Height = 95}
        page.Controls.Add(panel)

        AddLabel(panel, "From:", 15, 18)
        dtpFrom.SetBounds(60, 14, 130, 25)
        dtpFrom.Format = DateTimePickerFormat.Short
        dtpFrom.MaxDate = DateTime.Today
        dtpFrom.Value = New Date(DateTime.Today.Year, DateTime.Today.Month, 1)

        AddLabel(panel, "To:", 210, 18)
        dtpTo.SetBounds(240, 14, 130, 25)
        dtpTo.Format = DateTimePickerFormat.Short
        dtpTo.MaxDate = DateTime.Today
        dtpTo.Value = DateTime.Today

        btnShowProfit.Text = "Show"
        btnShowProfit.SetBounds(390, 11, 100, 30)

        lblProfitSummary.SetBounds(15, 48, 960, 44)
        lblProfitSummary.Font = New Font("Segoe UI", 10.0F, FontStyle.Bold)

        panel.Controls.Add(dtpFrom)
        panel.Controls.Add(dtpTo)
        panel.Controls.Add(btnShowProfit)
        panel.Controls.Add(lblProfitSummary)
    End Sub

    Private Sub btnShowProfit_Click(sender As Object, e As EventArgs) Handles btnShowProfit.Click
        LoadProfit()
    End Sub

    Private Sub LoadProfit()
        If Not AppSession.IsAdmin Then Return

        Dim fromDate = dtpFrom.Value.Date
        Dim toDate = dtpTo.Value.Date
        If fromDate > toDate Then
            lblProfitSummary.ForeColor = Color.Firebrick
            lblProfitSummary.Text = "The From date is after the To date."
            Return
        End If

        Dim s = ReportService.GetProfitSummary(fromDate, toDate).Rows(0)
        Dim revenue = Convert.ToDecimal(s("Revenue"))
        Dim cost = Convert.ToDecimal(s("Cost"))
        Dim creditGiven = Convert.ToDecimal(s("CreditGiven"))
        Dim debtPayments = Convert.ToDecimal(s("DebtPayments"))
        Dim profit = revenue - cost
        Dim margin = If(revenue > 0D, profit / revenue * 100D, 0D)

        lblProfitSummary.ForeColor = SystemColors.ControlText
        lblProfitSummary.Text =
            $"Revenue KES {revenue:N2}    Cost of goods KES {cost:N2}    PROFIT KES {profit:N2}  ({margin:N1}% margin)" &
            Environment.NewLine &
            $"Sold on credit in this period: KES {creditGiven:N2}    Debt payments received: KES {debtPayments:N2}"

        gridProfitDays.DataSource = ReportService.GetProfitByDay(fromDate, toDate)
        FormatMoney(gridProfitDays, "Revenue", "Cost", "Profit")
        gridProfitProducts.DataSource = ReportService.GetProfitByProduct(fromDate, toDate)
        FormatMoney(gridProfitProducts, "Revenue", "Cost", "Profit")
    End Sub

    ' ================= Expired stock =================

    Private Sub BuildExpiredTab()
        Dim page As New TabPage("Expired Stock")
        page.Tag = gridExpired
        tabs.TabPages.Add(page)

        page.Controls.Add(TwoGrids("Expired stock still on the shelf (do not sell, dispose of it)", gridExpired,
                                   "Disposal history (written off)", gridDisposals))

        Dim panel As New Panel With {.Dock = DockStyle.Top, .Height = 40}
        page.Controls.Add(panel)
        lblExpiredInfo.SetBounds(15, 10, 960, 25)
        lblExpiredInfo.Font = New Font("Segoe UI", 10.0F, FontStyle.Bold)
        panel.Controls.Add(lblExpiredInfo)
    End Sub

    Private Sub LoadExpired()
        gridExpired.DataSource = ReportService.GetExpiredReport()
        FormatMoney(gridExpired, "CostValue")
        gridDisposals.DataSource = ReportService.GetDisposals()

        If AppSession.IsAdmin Then
            lblExpiredInfo.Text = "Cost value of expired stock: KES " & ReportService.GetExpiredCostValue().ToString("N2") &
                                  "   (write it off in Products and Stock > Alerts)"
        Else
            lblExpiredInfo.Text = "Tell the owner about any expired stock listed below."
        End If
    End Sub

    ' ================= Debtors =================

    Private Sub BuildDebtorsTab()
        Dim page As New TabPage("Debtors")
        page.Tag = gridDebtors
        tabs.TabPages.Add(page)
        page.Controls.Add(gridDebtors)

        Dim panel As New Panel With {.Dock = DockStyle.Top, .Height = 40}
        page.Controls.Add(panel)
        lblDebtors.SetBounds(15, 10, 960, 25)
        lblDebtors.Font = New Font("Segoe UI", 10.0F, FontStyle.Bold)
        panel.Controls.Add(lblDebtors)
    End Sub

    Private Sub LoadDebtors()
        gridDebtors.DataSource = FarmerService.GetDebtors()
        FormatMoney(gridDebtors, "CreditLimit", "Balance")
        lblDebtors.Text = "Total owed to the shop: KES " & FarmerService.GetTotalOwed().ToString("N2")
    End Sub

    ' ================= Fast-moving =================

    Private Sub BuildFastTab()
        Dim page As New TabPage("Fast-Moving")
        page.Tag = gridFast
        tabs.TabPages.Add(page)
        page.Controls.Add(gridFast)

        Dim panel As New Panel With {.Dock = DockStyle.Top, .Height = 50}
        page.Controls.Add(panel)
        AddLabel(panel, "Period:", 15, 18)
        cboPeriod.SetBounds(70, 14, 150, 25)
        cboPeriod.DropDownStyle = ComboBoxStyle.DropDownList
        cboPeriod.Items.Add("Last 7 days")
        cboPeriod.Items.Add("Last 30 days")
        cboPeriod.Items.Add("Last 90 days")
        cboPeriod.SelectedIndex = 1
        panel.Controls.Add(cboPeriod)
        AddLabel(panel, "Top 20 by quantity sold. Compare InStock with Reorder to decide what to buy.", 240, 18)

        AddHandler cboPeriod.SelectedIndexChanged, AddressOf OnPeriodChanged
    End Sub

    Private Function PeriodDays() As Integer
        Select Case cboPeriod.SelectedIndex
            Case 0
                Return 7
            Case 2
                Return 90
            Case Else
                Return 30
        End Select
    End Function

    Private Sub OnPeriodChanged(sender As Object, e As EventArgs)
        LoadFast()
    End Sub

    Private Sub LoadFast()
        gridFast.DataSource = ReportService.GetFastMoving(PeriodDays())
        FormatMoney(gridFast, "Revenue")
    End Sub

    ' ================= Audit trail (Admin) =================

    Private Sub BuildAuditTab()
        Dim page As New TabPage("Audit Trail")
        page.Tag = gridAudit
        tabs.TabPages.Add(page)
        page.Controls.Add(gridAudit)

        Dim panel As New Panel With {.Dock = DockStyle.Top, .Height = 50}
        page.Controls.Add(panel)
        AddLabel(panel, "Action:", 15, 18)
        cboAction.SetBounds(70, 14, 220, 25)
        cboAction.DropDownStyle = ComboBoxStyle.DropDownList
        cboAction.Items.Add("All")
        For Each r As DataRow In ReportService.GetAuditActions().Rows
            cboAction.Items.Add(Convert.ToString(r("Action")))
        Next
        cboAction.SelectedIndex = 0
        panel.Controls.Add(cboAction)
        AddLabel(panel, "Latest 300 entries, newest first.", 310, 18)

        AddHandler cboAction.SelectedIndexChanged, AddressOf OnActionChanged
    End Sub

    Private Sub OnActionChanged(sender As Object, e As EventArgs)
        LoadAudit()
    End Sub

    Private Sub LoadAudit()
        If Not AppSession.IsAdmin Then Return
        Dim action = If(cboAction.SelectedIndex <= 0, "", Convert.ToString(cboAction.SelectedItem))
        gridAudit.DataSource = ReportService.GetAuditLog(action)
    End Sub

    ' ================= Export =================

    Private Shared Function Csv(value As String) As String
        Return """" & If(value, "").Replace("""", """""") & """"
    End Function

    Private Sub btnExport_Click(sender As Object, e As EventArgs) Handles btnExport.Click
        Dim page = tabs.SelectedTab
        Dim grid = TryCast(page.Tag, DataGridView)
        If grid Is Nothing OrElse grid.Rows.Count = 0 Then
            lblExportMsg.ForeColor = Color.Firebrick
            lblExportMsg.Text = "Nothing to export on this tab."
            Return
        End If

        Using dlg As New SaveFileDialog()
            dlg.Filter = "CSV file (*.csv)|*.csv"
            dlg.FileName = page.Text.Replace(" ", "-").ToLower() & "-" & Date.Today.ToString("yyyy-MM-dd") & ".csv"
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return

            Dim cols As New List(Of DataGridViewColumn)
            For Each col As DataGridViewColumn In grid.Columns
                If col.Visible Then cols.Add(col)
            Next

            Dim sb As New StringBuilder()
            sb.AppendLine(String.Join(",", cols.Select(Function(x) Csv(x.HeaderText))))
            For Each gridRow As DataGridViewRow In grid.Rows
                Dim values As New List(Of String)
                For Each col In cols
                    values.Add(Csv(Convert.ToString(gridRow.Cells(col.Index).Value, CultureInfo.InvariantCulture)))
                Next
                sb.AppendLine(String.Join(",", values))
            Next

            File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8)
            Audit.Write(AppSession.CurrentUserId, "REPORT_EXPORT", page.Text)
            lblExportMsg.ForeColor = Color.DarkGreen
            lblExportMsg.Text = "Saved to " & dlg.FileName
        End Using
    End Sub

End Class