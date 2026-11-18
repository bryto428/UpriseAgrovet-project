Module Program

    <STAThread>
    Sub Main()
        ' Started by Task Scheduler as:  UpriseAgrovet.exe /backup
        If Environment.GetCommandLineArgs().Skip(1).Any(
            Function(a) a.Equals("/backup", StringComparison.OrdinalIgnoreCase)) Then
            RunScheduledJobs()
            Return
        End If

        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)


        Database.Initialize()

        Using login As New LoginForm()
            If login.ShowDialog() <> DialogResult.OK Then Return
        End Using

        Application.Run(New MainForm())
    End Sub

    Private Sub RunScheduledJobs()
        Database.Initialize()

        Dim message As String = ""
        If Not BackupService.RunBackup("Scheduled (Task Scheduler)", message) Then
            Audit.Write(Nothing, "BACKUP_FAILED", message)
        End If

        If PortalService.IsConfigured() Then
            Dim portalMessage As String = ""
            If NetlifyService.HasToken() Then
                If Not NetlifyService.PublishAndUpload(portalMessage) Then
                    Audit.Write(Nothing, "PORTAL_UPLOAD_FAILED", portalMessage)
                End If
            Else
                PortalService.Publish(portalMessage)
            End If
        End If
    End Sub

End Module