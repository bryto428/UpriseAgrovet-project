Public Class MainForm

    Private ReadOnly lblAlerts As New Label() With {
        .AutoSize = True, .Left = 20, .Top = 60, .Font = New Font("Segoe UI", 11.0F, FontStyle.Bold)}
    Private ReadOnly lblBackupStatus As New Label() With {
        .AutoSize = True, .Left = 20, .Top = 95, .Font = New Font("Segoe UI", 10.0F)}

    Private Sub MainForm_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        lblWelcome.Text = $"Logged in as {AppSession.CurrentUsername} ({AppSession.CurrentRole})"

        ' Role-based access: cashiers never see profit or user management
        mnuProfit.Visible = AppSession.IsAdmin
        mnuUsers.Visible = AppSession.IsAdmin
        mnuReports.DropDownItems.Clear()   ' Reports opens one screen; the tabs inside handle the roles

        If AppSession.IsAdmin Then AddAdminToolsMenu()

        Controls.Add(lblAlerts)
        Controls.Add(lblBackupStatus)
        lblAlerts.BringToFront()
        lblBackupStatus.BringToFront()

        ShowAlertSummary()
        RunAutomaticBackup()
        ShowBackupStatus()
        lblWelcome.ForeColor = Theme.DarkGreen
        Theme.AddFooter(Me, "Uprise Agrovet  |  Stock, Sales and Farmer Credit Management System")
        Theme.Apply(Me)
    End Sub

    ' ---------- Admin menu: Backup and Portal ----------

    Private Sub AddAdminToolsMenu()
        Dim item As New ToolStripMenuItem("Backup and Portal")
        AddHandler item.Click, AddressOf OnAdminToolsClick
        Dim strip = mnuLogout.Owner
        If strip IsNot Nothing Then
            strip.Items.Insert(strip.Items.IndexOf(mnuLogout), item)
        End If
    End Sub

    Private Sub OnAdminToolsClick(sender As Object, e As EventArgs)
        If Not AppSession.IsAdmin Then Return
        Using f As New AdminToolsForm()
            f.ShowDialog(Me)
        End Using
        ShowBackupStatus()
    End Sub

    ' ---------- Daily automatic backup ----------

    Private Sub RunAutomaticBackup()
        If BackupService.BackedUpToday() Then Return

        Dim message As String = ""
        If Not BackupService.RunBackup("Automatic (first start of the day)", message) Then
            Audit.Write(AppSession.CurrentUserId, "BACKUP_FAILED", message)
            If AppSession.IsAdmin Then
                MessageBox.Show("The daily backup failed:" & Environment.NewLine & message & Environment.NewLine &
                                Environment.NewLine & "Open Backup and Portal to choose a working backup folder.",
                                "Backup warning", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End If
        End If
    End Sub

    Private Sub ShowBackupStatus()
        If Not AppSession.IsAdmin Then
            lblBackupStatus.Text = ""
            Return
        End If

        If BackupService.BackedUpToday() Then
            lblBackupStatus.ForeColor = Color.DarkGreen
            lblBackupStatus.Text = "Last backup: " & BackupService.LastBackupText()
        Else
            lblBackupStatus.ForeColor = Color.Firebrick
            lblBackupStatus.Text = "WARNING: no backup today. Last backup: " & BackupService.LastBackupText()
        End If
    End Sub

    ' ---------- Alerts ----------

    Private Sub ShowAlertSummary()
        Dim expired = StockService.CountExpiredBatches()
        Dim near = StockService.CountNearExpiry()
        Dim low = StockService.CountLowStock()

        If expired + near + low = 0 Then
            lblAlerts.ForeColor = Color.DarkGreen
            lblAlerts.Text = "No stock alerts."
        Else
            lblAlerts.ForeColor = Color.Firebrick
            lblAlerts.Text = $"Stock alerts: {expired} expired batch(es), {near} expiring within 30 days, " &
                             $"{low} product(s) low on stock. Open Products and Stock > Alerts."
        End If
    End Sub

    ' ---------- Menu actions ----------

    Private Sub mnuUsers_Click(sender As Object, e As EventArgs) Handles mnuUsers.Click
        If Not AppSession.IsAdmin Then Return
        Using f As New UsersForm()
            f.ShowDialog(Me)
        End Using
    End Sub

    Private Sub mnuStock_Click(sender As Object, e As EventArgs) Handles mnuStock.Click
        Using f As New ProductsForm()
            f.ShowDialog(Me)
        End Using
        ShowAlertSummary()
    End Sub

    Private Sub mnuSales_Click(sender As Object, e As EventArgs) Handles mnuSales.Click
        Using f As New PosForm()
            f.ShowDialog(Me)
        End Using
        ShowAlertSummary()
    End Sub

    Private Sub mnuFarmers_Click(sender As Object, e As EventArgs) Handles mnuFarmers.Click
        Using f As New FarmersForm()
            f.ShowDialog(Me)
        End Using
    End Sub

    Private Sub mnuReports_Click(sender As Object, e As EventArgs) Handles mnuReports.Click
        Using f As New ReportsForm()
            f.ShowDialog(Me)
        End Using
    End Sub

    Private Sub mnuLogout_Click(sender As Object, e As EventArgs) Handles mnuLogout.Click
        Me.Close()
    End Sub

    Private Sub MainForm_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
        Audit.Write(AppSession.CurrentUserId, "LOGOUT")

        ' End-of-day safety: back up again if the last backup is more than 2 hours old
        If BackupService.MinutesSinceLastBackup() > 120 Then
            Dim message As String = ""
            If Not BackupService.RunBackup("Automatic (closing)", message) Then
                Audit.Write(AppSession.CurrentUserId, "BACKUP_FAILED", message)
            End If
        End If
        ' Keep the farmer portal current: upload when the Admin closes, if balances changed
        If AppSession.IsAdmin AndAlso
           NetlifyService.HasToken() AndAlso
           PortalService.IsConfigured() AndAlso
           NetlifyService.PortalNeedsUpload() Then
            Dim portalMessage As String = ""
            If Not NetlifyService.PublishAndUpload(portalMessage) Then
                Audit.Write(AppSession.CurrentUserId, "PORTAL_UPLOAD_FAILED", portalMessage)
            End If
        End If
    End Sub

End Class