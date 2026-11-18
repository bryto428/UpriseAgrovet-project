Imports System.IO

Public Class AdminToolsForm
    Inherits Form

    Private ReadOnly tabs As New TabControl() With {.Dock = DockStyle.Fill}

    ' --- Backup tab ---
    Private ReadOnly lblBackupFolder As New Label()
    Private ReadOnly lblLastBackup As New Label()
    Private ReadOnly lblBackupMsg As New Label()
    Private ReadOnly txtExePath As New TextBox()
    Private ReadOnly gridBackups As DataGridView = MakeGrid()
    Private WithEvents btnChooseBackup As New Button()
    Private WithEvents btnBackupNow As New Button()

    ' --- Portal tab ---
    Private ReadOnly lblPortalFolder As New Label()
    Private ReadOnly txtSiteUrl As New TextBox()
    Private ReadOnly lblPortalMsg As New Label()
    Private ReadOnly gridPortal As DataGridView = MakeGrid()
    Private WithEvents btnChoosePortal As New Button()
    Private WithEvents btnSaveUrl As New Button()
    Private WithEvents btnPublish As New Button()
    Private WithEvents btnLinks As New Button()
    Private WithEvents btnRegenerate As New Button()

    ' --- Portal tab: automatic upload (Stage 6b) ---
    Private ReadOnly txtToken As New TextBox()
    Private ReadOnly txtSiteId As New TextBox()
    Private ReadOnly lblTokenState As New Label()
    Private WithEvents btnSaveToken As New Button()
    Private WithEvents btnClearToken As New Button()
    Private WithEvents btnSaveSiteId As New Button()
    Private WithEvents btnPublishUpload As New Button()

    Public Sub New()
        Text = "Backup and Portal"
        StartPosition = FormStartPosition.CenterParent
        ClientSize = New Size(980, 700)
        Controls.Add(tabs)

        BuildBackupTab()
        BuildPortalTab()
        RefreshBackup()
        RefreshPortal()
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

    Private Shared Sub AddLabel(parent As Control, caption As String, x As Integer, y As Integer,
                                Optional width As Integer = 0, Optional height As Integer = 0)
        Dim lbl As New Label With {.Text = caption, .Left = x, .Top = y}
        If width > 0 Then
            lbl.AutoSize = False
            lbl.Width = width
            lbl.Height = height
        Else
            lbl.AutoSize = True
        End If
        parent.Controls.Add(lbl)
    End Sub

    Private Shared Sub ShowMsg(lbl As Label, isError As Boolean, text As String)
        lbl.ForeColor = If(isError, Color.Firebrick, Color.DarkGreen)
        lbl.Text = text
    End Sub

    ' ================= Backup tab =================

    Private Sub BuildBackupTab()
        Dim page As New TabPage("Backup")
        tabs.TabPages.Add(page)
        page.Controls.Add(gridBackups)

        Dim panel As New Panel With {.Dock = DockStyle.Top, .Height = 270}
        page.Controls.Add(panel)

        AddLabel(panel, "Backup folder:", 15, 18)
        lblBackupFolder.SetBounds(120, 18, 620, 22)
        lblBackupFolder.AutoEllipsis = True
        lblBackupFolder.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        btnChooseBackup.Text = "Choose folder..."
        btnChooseBackup.SetBounds(760, 12, 170, 30)

        AddLabel(panel, "Choose a folder inside OneDrive or Google Drive, so every backup is copied to the cloud " &
                        "automatically. The system backs up the first time it is opened each day and again when it is " &
                        "closed. Keep that folder private: the backups contain your customer and password data.",
                 15, 48, 940, 50)

        AddLabel(panel, "Last backup:", 15, 106)
        lblLastBackup.SetBounds(120, 106, 400, 22)
        lblLastBackup.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)

        btnBackupNow.Text = "Back up now"
        btnBackupNow.SetBounds(15, 134, 170, 34)
        lblBackupMsg.SetBounds(200, 141, 740, 25)

        AddLabel(panel, "Optional: back up every evening even if nobody opens the system. In Windows Task Scheduler " &
                        "(Create Basic Task > Daily > Start a program) use:",
                 15, 182, 940, 38)
        AddLabel(panel, "Program/script:", 15, 226)
        txtExePath.SetBounds(120, 222, 700, 25)
        txtExePath.ReadOnly = True
        txtExePath.Text = Application.ExecutablePath
        AddLabel(panel, "Add arguments:  /backup", 830, 226)

        panel.Controls.Add(lblBackupFolder)
        panel.Controls.Add(btnChooseBackup)
        panel.Controls.Add(lblLastBackup)
        panel.Controls.Add(btnBackupNow)
        panel.Controls.Add(lblBackupMsg)
        panel.Controls.Add(txtExePath)
    End Sub

    Private Sub RefreshBackup()
        lblBackupFolder.Text = BackupService.GetBackupFolder()
        lblLastBackup.Text = BackupService.LastBackupText()
        gridBackups.DataSource = BackupService.ListBackups()
    End Sub

    Private Sub btnChooseBackup_Click(sender As Object, e As EventArgs) Handles btnChooseBackup.Click
        Using dlg As New FolderBrowserDialog()
            dlg.Description = "Choose the backup folder (use a OneDrive or Google Drive folder for cloud backup)"
            dlg.UseDescriptionForTitle = True
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
            BackupService.SetBackupFolder(dlg.SelectedPath)
        End Using
        RefreshBackup()
        ShowMsg(lblBackupMsg, False, "Backup folder saved.")
    End Sub

    Private Sub btnBackupNow_Click(sender As Object, e As EventArgs) Handles btnBackupNow.Click
        Dim message As String = ""
        Dim ok = BackupService.RunBackup("Manual", message)
        ShowMsg(lblBackupMsg, Not ok, message)
        RefreshBackup()
    End Sub

    ' ================= Portal tab =================

    Private Sub BuildPortalTab()
        Dim page As New TabPage("Farmer Portal")
        tabs.TabPages.Add(page)
        page.Controls.Add(gridPortal)

        Dim panel As New Panel With {.Dock = DockStyle.Top, .Height = 430}
        page.Controls.Add(panel)

        AddLabel(panel, "Portal folder:", 15, 18)
        lblPortalFolder.SetBounds(120, 18, 620, 22)
        lblPortalFolder.AutoEllipsis = True
        lblPortalFolder.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        btnChoosePortal.Text = "Choose folder..."
        btnChoosePortal.SetBounds(760, 12, 170, 30)

        AddLabel(panel, "Website address:", 15, 58)
        txtSiteUrl.SetBounds(120, 54, 620, 25)
        btnSaveUrl.Text = "Save address"
        btnSaveUrl.SetBounds(760, 51, 170, 30)

        AddLabel(panel, "Netlify token:", 15, 98)
        txtToken.SetBounds(120, 94, 440, 25)
        txtToken.UseSystemPasswordChar = True
        btnSaveToken.Text = "Save token"
        btnSaveToken.SetBounds(575, 91, 120, 30)
        btnClearToken.Text = "Remove token"
        btnClearToken.SetBounds(705, 91, 130, 30)
        lblTokenState.SetBounds(120, 124, 800, 22)

        AddLabel(panel, "Site ID (optional):", 15, 154)
        txtSiteId.SetBounds(140, 150, 420, 25)
        btnSaveSiteId.Text = "Save Site ID"
        btnSaveSiteId.SetBounds(575, 147, 120, 30)

        btnPublishUpload.Text = "Publish and upload"
        btnPublishUpload.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        btnPublishUpload.SetBounds(15, 195, 220, 38)
        btnPublish.Text = "Publish only"
        btnPublish.SetBounds(245, 195, 150, 38)
        btnLinks.Text = "Export farmer links (CSV)"
        btnLinks.SetBounds(405, 195, 230, 38)
        btnRegenerate.Text = "New link for selected farmer"
        btnRegenerate.SetBounds(645, 195, 230, 38)

        lblPortalMsg.SetBounds(15, 245, 940, 40)

        AddLabel(panel, "How it works: Publish and upload prepares one small data file per farmer and sends the portal to your " &
                        "Netlify site in one step. With a token saved, the system also uploads by itself when the Admin closes it " &
                        "(if balances changed) and in the evening scheduled task. Create the token in Netlify under Applications > " &
                        "Personal access tokens > New access token, paste it above, and click Save token. It is stored encrypted on " &
                        "this computer for this Windows user only. If Netlify says it cannot find the site, copy the Site ID from " &
                        "Project configuration > General and save it above. Farmers see their balance and last 10 entries only. " &
                        "Anyone with a link can see that farmer's balance, so send each link only to its owner, and use 'New link' " &
                        "if one is ever shared by mistake.",
                 15, 295, 940, 125)

        panel.Controls.Add(lblPortalFolder)
        panel.Controls.Add(btnChoosePortal)
        panel.Controls.Add(txtSiteUrl)
        panel.Controls.Add(btnSaveUrl)
        panel.Controls.Add(txtToken)
        panel.Controls.Add(btnSaveToken)
        panel.Controls.Add(btnClearToken)
        panel.Controls.Add(lblTokenState)
        panel.Controls.Add(txtSiteId)
        panel.Controls.Add(btnSaveSiteId)
        panel.Controls.Add(btnPublishUpload)
        panel.Controls.Add(btnPublish)
        panel.Controls.Add(btnLinks)
        panel.Controls.Add(btnRegenerate)
        panel.Controls.Add(lblPortalMsg)
    End Sub

    Private Sub RefreshPortal()
        Dim folder = PortalService.GetPortalFolder()
        lblPortalFolder.Text = If(folder = "", "(not chosen yet)", folder)
        txtSiteUrl.Text = PortalService.GetSiteUrl()
        txtSiteId.Text = SettingsService.GetSetting("NetlifySiteId")

        If NetlifyService.HasToken() Then
            lblTokenState.ForeColor = Color.DarkGreen
            lblTokenState.Text = "A token is saved (encrypted on this computer). Automatic upload is ON."
        Else
            lblTokenState.ForeColor = Color.Firebrick
            lblTokenState.Text = "No token saved. Automatic upload is OFF (you can still publish and upload by hand)."
        End If

        gridPortal.DataSource = FarmerService.GetFarmers()
        If gridPortal.Columns.Contains("CreditLimit") Then gridPortal.Columns("CreditLimit").DefaultCellStyle.Format = "N2"
        If gridPortal.Columns.Contains("Balance") Then gridPortal.Columns("Balance").DefaultCellStyle.Format = "N2"
    End Sub

    Private Sub btnChoosePortal_Click(sender As Object, e As EventArgs) Handles btnChoosePortal.Click
        Using dlg As New FolderBrowserDialog()
            dlg.Description = "Choose the portal folder (the one that contains index.html)"
            dlg.UseDescriptionForTitle = True
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return

            If Not PortalService.IsPortalFolder(dlg.SelectedPath) Then
                ShowMsg(lblPortalMsg, True, "That folder has no index.html, so it is not the portal folder.")
                Return
            End If
            SettingsService.SetSetting("PortalFolder", dlg.SelectedPath)
        End Using
        RefreshPortal()
        ShowMsg(lblPortalMsg, False, "Portal folder saved.")
    End Sub

    Private Sub btnSaveUrl_Click(sender As Object, e As EventArgs) Handles btnSaveUrl.Click
        Dim url = txtSiteUrl.Text.Trim()
        If Not url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) Then
            ShowMsg(lblPortalMsg, True, "The address must start with https:// (for example https://uprise-agrovet.netlify.app).")
            Return
        End If
        SettingsService.SetSetting("PortalUrl", url)
        ShowMsg(lblPortalMsg, False, "Website address saved.")
    End Sub

    Private Sub btnPublish_Click(sender As Object, e As EventArgs) Handles btnPublish.Click
        Dim message As String = ""
        Dim ok = PortalService.Publish(message)
        ShowMsg(lblPortalMsg, Not ok, message)
    End Sub

    Private Sub btnLinks_Click(sender As Object, e As EventArgs) Handles btnLinks.Click
        Using dlg As New SaveFileDialog()
            dlg.Filter = "CSV file (*.csv)|*.csv"
            dlg.FileName = "farmer-links.csv"
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return

            Dim message As String = ""
            Dim ok = PortalService.ExportLinks(dlg.FileName, message)
            ShowMsg(lblPortalMsg, Not ok, message)
        End Using
    End Sub

    Private Sub btnRegenerate_Click(sender As Object, e As EventArgs) Handles btnRegenerate.Click
        If gridPortal.CurrentRow Is Nothing Then
            ShowMsg(lblPortalMsg, True, "Select a farmer in the list first.")
            Return
        End If

        Dim id = Convert.ToInt32(gridPortal.CurrentRow.Cells("ID").Value)
        Dim name = Convert.ToString(gridPortal.CurrentRow.Cells("Name").Value)
        Dim problem = PortalService.RegenerateToken(id)
        If problem <> "" Then
            ShowMsg(lblPortalMsg, True, problem)
        Else
            ShowMsg(lblPortalMsg, False, name & " has a new link. Use Publish and upload, then send the new link. The old link stops working after the upload.")
        End If
    End Sub

    ' ================= Portal tab: automatic upload =================

    Private Sub btnSaveToken_Click(sender As Object, e As EventArgs) Handles btnSaveToken.Click
        Dim token = txtToken.Text.Trim()
        If token.Length < 20 Then
            ShowMsg(lblPortalMsg, True, "That does not look like a Netlify token. Copy the whole token from Netlify.")
            Return
        End If

        Try
            NetlifyService.SaveToken(token)
        Catch ex As Exception
            ShowMsg(lblPortalMsg, True, "Could not save the token: " & ex.Message)
            Return
        End Try

        txtToken.Clear()          ' never keep it on screen
        Audit.Write(AppSession.CurrentUserId, "NETLIFY_TOKEN_SAVED", "")
        RefreshPortal()
        ShowMsg(lblPortalMsg, False, "Token saved (encrypted). Now try Publish and upload.")
    End Sub

    Private Sub btnClearToken_Click(sender As Object, e As EventArgs) Handles btnClearToken.Click
        NetlifyService.ClearToken()
        Audit.Write(AppSession.CurrentUserId, "NETLIFY_TOKEN_REMOVED", "")
        RefreshPortal()
        ShowMsg(lblPortalMsg, False, "Token removed. Automatic upload is off. (To cancel it completely, also delete it in Netlify.)")
    End Sub

    Private Sub btnSaveSiteId_Click(sender As Object, e As EventArgs) Handles btnSaveSiteId.Click
        SettingsService.SetSetting("NetlifySiteId", txtSiteId.Text.Trim())
        ShowMsg(lblPortalMsg, False, "Site ID saved.")
    End Sub

    Private Sub btnPublishUpload_Click(sender As Object, e As EventArgs) Handles btnPublishUpload.Click
        Me.Cursor = Cursors.WaitCursor
        Try
            Dim message As String = ""
            Dim ok = NetlifyService.PublishAndUpload(message)
            ShowMsg(lblPortalMsg, Not ok, message)
        Finally
            Me.Cursor = Cursors.Default
        End Try
    End Sub

End Class