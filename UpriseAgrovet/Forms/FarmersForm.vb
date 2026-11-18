Imports System.IO
Imports System.Text

Public Class FarmersForm
    Inherits Form
    Private WithEvents btnCopyLink As New Button()
    Private WithEvents btnWhatsApp As New Button()
    Private ReadOnly tabs As New TabControl() With {.Dock = DockStyle.Fill}
    Private loading As Boolean = False

    ' --- Farmers tab ---
    Private ReadOnly gridFarmers As DataGridView = MakeGrid()
    Private ReadOnly txtName As New TextBox()
    Private ReadOnly txtPhone As New TextBox()
    Private ReadOnly txtVillage As New TextBox()
    Private ReadOnly numLimit As New NumericUpDown()
    Private ReadOnly lblFarmMsg As New Label()
    Private WithEvents btnAddFarmer As New Button()
    Private WithEvents btnUpdateFarmer As New Button()
    Private WithEvents btnClearFarmer As New Button()
    Private selectedFarmerId As Integer = 0

    ' --- Payments tab ---
    Private ReadOnly cboPayFarmer As New ComboBox()
    Private ReadOnly lblPayInfo As New Label()
    Private ReadOnly numAmount As New NumericUpDown()
    Private ReadOnly cboMethod As New ComboBox()
    Private ReadOnly lblPayMsg As New Label()
    Private ReadOnly gridLedger As DataGridView = MakeGrid()
    Private WithEvents btnPay As New Button()

    ' --- Debtors tab ---
    Private ReadOnly gridDebtors As DataGridView = MakeGrid()
    Private ReadOnly lblOwed As New Label()
    Private ReadOnly lblDebtMsg As New Label()
    Private WithEvents btnExport As New Button()

    Public Sub New()
        Text = "Farmers and Credit"
        StartPosition = FormStartPosition.CenterParent
        ClientSize = New Size(980, 620)
        Controls.Add(tabs)

        BuildFarmersTab()
        BuildPaymentsTab()
        BuildDebtorsTab()

        RefreshAll()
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

    Private Shared Sub ShowMsg(lbl As Label, problem As String, successText As String)
        If problem = "" Then
            lbl.ForeColor = Color.DarkGreen
            lbl.Text = successText
        Else
            lbl.ForeColor = Color.Firebrick
            lbl.Text = problem
        End If
    End Sub

    Private Shared Sub FormatMoney(grid As DataGridView, ParamArray columnNames() As String)
        For Each n In columnNames
            If grid.Columns.Contains(n) Then grid.Columns(n).DefaultCellStyle.Format = "N2"
        Next
    End Sub

    ' ================= Farmers tab =================

    Private Sub BuildFarmersTab()
        Dim page As New TabPage("Farmers")
        tabs.TabPages.Add(page)
        page.Controls.Add(gridFarmers)

        Dim panel As New Panel With {.Dock = DockStyle.Top, .Height = 165}
        page.Controls.Add(panel)

        AddLabel(panel, "Name", 15, 18)
        txtName.SetBounds(90, 15, 220, 25)
        AddLabel(panel, "Phone", 335, 18)
        txtPhone.SetBounds(390, 15, 150, 25)
        AddLabel(panel, "Village", 565, 18)
        txtVillage.SetBounds(620, 15, 160, 25)

        AddLabel(panel, "Credit limit (KES)", 15, 55)
        numLimit.SetBounds(140, 52, 130, 25)
        numLimit.DecimalPlaces = 2
        numLimit.Maximum = 10000000
        numLimit.Enabled = AppSession.IsAdmin   ' only the Admin grants credit

        If Not AppSession.IsAdmin Then
            AddLabel(panel, "Only the Admin can set credit limits. New farmers start with no credit.", 290, 56)
        End If

        btnAddFarmer.Text = "Add farmer"
        btnAddFarmer.SetBounds(15, 88, 130, 30)
        btnUpdateFarmer.Text = "Update selected"
        btnUpdateFarmer.SetBounds(155, 88, 140, 30)
        btnUpdateFarmer.Visible = AppSession.IsAdmin
        btnClearFarmer.Text = "Clear"
        btnClearFarmer.SetBounds(305, 88, 80, 30)
        lblFarmMsg.SetBounds(400, 93, 560, 25)

        panel.Controls.Add(txtName)
        panel.Controls.Add(txtPhone)
        panel.Controls.Add(txtVillage)
        panel.Controls.Add(numLimit)
        panel.Controls.Add(btnAddFarmer)
        panel.Controls.Add(btnUpdateFarmer)
        panel.Controls.Add(btnClearFarmer)
        panel.Controls.Add(lblFarmMsg)
        btnCopyLink.Text = "Copy portal link message"
        btnCopyLink.SetBounds(15, 125, 210, 30)
        btnWhatsApp.Text = "Send via WhatsApp"
        btnWhatsApp.SetBounds(235, 125, 180, 30)
        panel.Controls.Add(btnCopyLink)
        panel.Controls.Add(btnWhatsApp)
        AddHandler gridFarmers.SelectionChanged, AddressOf OnFarmerSelected
    End Sub

    Private Sub OnFarmerSelected(sender As Object, e As EventArgs)
        If loading OrElse gridFarmers.CurrentRow Is Nothing Then Return
        Dim c = gridFarmers.CurrentRow.Cells
        selectedFarmerId = Convert.ToInt32(c("ID").Value)
        txtName.Text = Convert.ToString(c("Name").Value)
        txtPhone.Text = Convert.ToString(c("Phone").Value)
        txtVillage.Text = Convert.ToString(c("Village").Value)
        numLimit.Value = Convert.ToDecimal(c("CreditLimit").Value)
    End Sub

    Private Sub ClearFarmerFields()
        selectedFarmerId = 0
        txtName.Clear()
        txtPhone.Clear()
        txtVillage.Clear()
        numLimit.Value = 0
    End Sub

    Private Sub btnAddFarmer_Click(sender As Object, e As EventArgs) Handles btnAddFarmer.Click
        Dim problem = FarmerService.AddFarmer(txtName.Text, txtPhone.Text, txtVillage.Text, numLimit.Value)
        ShowMsg(lblFarmMsg, problem, "Farmer added.")
        If problem = "" Then
            ClearFarmerFields()
            RefreshAll()
        End If
    End Sub

    Private Sub btnUpdateFarmer_Click(sender As Object, e As EventArgs) Handles btnUpdateFarmer.Click
        Dim problem = FarmerService.UpdateFarmer(selectedFarmerId, txtName.Text, txtPhone.Text,
                                                 txtVillage.Text, numLimit.Value)
        ShowMsg(lblFarmMsg, problem, "Farmer updated.")
        If problem = "" Then RefreshAll()
    End Sub

    Private Sub btnClearFarmer_Click(sender As Object, e As EventArgs) Handles btnClearFarmer.Click
        ClearFarmerFields()
        lblFarmMsg.Text = ""
    End Sub

    ' ================= Payments tab =================

    Private Sub BuildPaymentsTab()
        Dim page As New TabPage("Payments")
        tabs.TabPages.Add(page)
        page.Controls.Add(gridLedger)

        Dim panel As New Panel With {.Dock = DockStyle.Top, .Height = 130}
        page.Controls.Add(panel)

        AddLabel(panel, "Farmer", 15, 18)
        cboPayFarmer.SetBounds(90, 15, 330, 25)
        cboPayFarmer.DropDownStyle = ComboBoxStyle.DropDownList
        lblPayInfo.SetBounds(440, 18, 520, 22)
        lblPayInfo.Font = New Font("Segoe UI", 10.0F, FontStyle.Bold)

        AddLabel(panel, "Amount paid (KES)", 15, 58)
        numAmount.SetBounds(140, 55, 130, 25)
        numAmount.DecimalPlaces = 2
        numAmount.Maximum = 10000000
        AddLabel(panel, "Method", 290, 58)
        cboMethod.SetBounds(345, 55, 100, 25)
        cboMethod.DropDownStyle = ComboBoxStyle.DropDownList
        cboMethod.Items.Add("Cash")
        cboMethod.Items.Add("M-Pesa")
        cboMethod.SelectedIndex = 0

        btnPay.Text = "Record payment"
        btnPay.SetBounds(465, 52, 160, 32)
        lblPayMsg.SetBounds(15, 95, 940, 25)

        panel.Controls.Add(cboPayFarmer)
        panel.Controls.Add(lblPayInfo)
        panel.Controls.Add(numAmount)
        panel.Controls.Add(cboMethod)
        panel.Controls.Add(btnPay)
        panel.Controls.Add(lblPayMsg)

        AddHandler cboPayFarmer.SelectedIndexChanged, AddressOf OnPayFarmerChanged
    End Sub

    Private Function SelectedPayFarmerId() As Integer
        Dim item = TryCast(cboPayFarmer.SelectedItem, DataRowView)
        If item Is Nothing Then Return 0
        Return Convert.ToInt32(item("ID"))
    End Function

    Private Sub OnPayFarmerChanged(sender As Object, e As EventArgs)
        If loading Then Return
        RefreshLedger()
    End Sub

    Private Sub RefreshLedger()
        Dim id = SelectedPayFarmerId()
        If id = 0 Then
            lblPayInfo.Text = ""
            gridLedger.DataSource = Nothing
            Return
        End If
        Dim balance = FarmerService.GetBalance(id)
        Dim limit = FarmerService.GetLimit(id)
        lblPayInfo.Text = $"Balance KES {balance:N2}   (limit KES {limit:N2})"
        gridLedger.DataSource = FarmerService.GetLedger(id)
        FormatMoney(gridLedger, "Amount")
    End Sub

    Private Sub btnPay_Click(sender As Object, e As EventArgs) Handles btnPay.Click
        Dim id = SelectedPayFarmerId()
        If id = 0 Then
            ShowMsg(lblPayMsg, "Choose a farmer first.", "")
            Return
        End If

        Dim problem = FarmerService.RecordPayment(id, numAmount.Value, Convert.ToString(cboMethod.SelectedItem))
        ShowMsg(lblPayMsg, problem, "Payment recorded.")
        If problem = "" Then
            numAmount.Value = 0
            RefreshAll()
        End If
    End Sub

    ' ================= Debtors tab =================

    Private Sub BuildDebtorsTab()
        Dim page As New TabPage("Debtors")
        tabs.TabPages.Add(page)
        page.Controls.Add(gridDebtors)

        Dim panel As New Panel With {.Dock = DockStyle.Top, .Height = 80}
        page.Controls.Add(panel)

        lblOwed.Font = New Font("Segoe UI", 12.0F, FontStyle.Bold)
        lblOwed.SetBounds(15, 12, 500, 28)
        btnExport.Text = "Export SMS reminder list (CSV)"
        btnExport.SetBounds(15, 44, 260, 30)
        lblDebtMsg.SetBounds(290, 49, 660, 25)

        panel.Controls.Add(lblOwed)
        panel.Controls.Add(btnExport)
        panel.Controls.Add(lblDebtMsg)
    End Sub

    Private Shared Function Csv(value As String) As String
        Return """" & If(value, "").Replace("""", """""") & """"
    End Function

    Private Sub btnExport_Click(sender As Object, e As EventArgs) Handles btnExport.Click
        Dim dt = FarmerService.GetDebtors()
        If dt.Rows.Count = 0 Then
            ShowMsg(lblDebtMsg, "There are no debtors to export.", "")
            Return
        End If

        Using dlg As New SaveFileDialog()
            dlg.Filter = "CSV file (*.csv)|*.csv"
            dlg.FileName = "debtors-" & Date.Today.ToString("yyyy-MM-dd") & ".csv"
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return

            Dim sb As New StringBuilder()
            sb.AppendLine("Name,Phone,Balance,Message")
            For Each r As DataRow In dt.Rows
                Dim farmerName = Convert.ToString(r("Name"))
                Dim balance = Convert.ToDecimal(r("Balance")).ToString("N2")
                Dim sms = "Dear " & farmerName & ", your balance at Uprise Agrovet is KES " & balance &
                          ". Kindly clear it. Thank you."
                sb.AppendLine(Csv(farmerName) & "," & Csv(Convert.ToString(r("Phone"))) & "," &
                              Csv(balance) & "," & Csv(sms))
            Next

            File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8)
            Audit.Write(AppSession.CurrentUserId, "DEBTORS_EXPORT", dt.Rows.Count & " farmers")
            ShowMsg(lblDebtMsg, "", "Saved " & dt.Rows.Count & " debtors to " & dlg.FileName)
        End Using
    End Sub

    ' ================= refreshing =================

    Private Sub RefreshAll()
        loading = True

        gridFarmers.DataSource = FarmerService.GetFarmers()
        FormatMoney(gridFarmers, "CreditLimit", "Balance")

        gridDebtors.DataSource = FarmerService.GetDebtors()
        FormatMoney(gridDebtors, "CreditLimit", "Balance")
        lblOwed.Text = "Total owed to the shop: KES " & FarmerService.GetTotalOwed().ToString("N2")

        ' Rebuild the payment drop-down but keep the same farmer selected
        Dim keep = SelectedPayFarmerId()
        cboPayFarmer.DisplayMember = "Name"
        cboPayFarmer.ValueMember = "ID"
        cboPayFarmer.DataSource = FarmerService.GetFarmerList()
        If keep > 0 Then
            For i = 0 To cboPayFarmer.Items.Count - 1
                Dim row = TryCast(cboPayFarmer.Items(i), DataRowView)
                If row IsNot Nothing AndAlso Convert.ToInt32(row("ID")) = keep Then
                    cboPayFarmer.SelectedIndex = i
                    Exit For
                End If
            Next
        End If

        loading = False
        RefreshLedger()
    End Sub

    Private Sub btnCopyLink_Click(sender As Object, e As EventArgs) Handles btnCopyLink.Click
        Dim link As String = ""
        Dim sms As String = ""
        Dim phone As String = ""
        Dim problem = PortalService.GetFarmerShare(selectedFarmerId, link, sms, phone)
        If problem = "" Then Clipboard.SetText(sms)
        ShowMsg(lblFarmMsg, problem, "Message copied. Paste it into an SMS or WhatsApp chat to " & txtName.Text & ".")
    End Sub

    Private Sub btnWhatsApp_Click(sender As Object, e As EventArgs) Handles btnWhatsApp.Click
        Dim link As String = ""
        Dim sms As String = ""
        Dim phone As String = ""
        Dim problem = PortalService.GetFarmerShare(selectedFarmerId, link, sms, phone)
        If problem <> "" Then
            ShowMsg(lblFarmMsg, problem, "")
            Return
        End If

        Dim url = "https://wa.me/" & phone & "?text=" & Uri.EscapeDataString(sms)
        Process.Start(New ProcessStartInfo(url) With {.UseShellExecute = True})
        ShowMsg(lblFarmMsg, "", "WhatsApp opened with the message. Check the number, then press Send.")
    End Sub

End Class