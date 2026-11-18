Imports System.IO
Imports System.IO.Compression
Imports System.Net.Http
Imports System.Net.Http.Headers
Imports System.Security.Cryptography
Imports System.Text

Module NetlifyService

    Private ReadOnly Entropy As Byte() = Encoding.UTF8.GetBytes("UpriseAgrovet.NetlifyToken.v1")

    ' Only these file types are ever uploaded (so a stray .csv with farmer links can never go online)
    Private ReadOnly UploadExtensions As String() =
        {".html", ".css", ".js", ".json", ".png", ".jpg", ".jpeg", ".svg", ".ico", ".webp"}

    ' ---------- The token (encrypted with Windows, for the current Windows user only) ----------

    Public Sub SaveToken(token As String)
        Dim protectedBytes = ProtectedData.Protect(Encoding.UTF8.GetBytes(token.Trim()), Entropy,
                                                   DataProtectionScope.CurrentUser)
        SettingsService.SetSetting("NetlifyToken", Convert.ToBase64String(protectedBytes))
    End Sub

    Public Sub ClearToken()
        SettingsService.SetSetting("NetlifyToken", "")
    End Sub

    Private Function GetToken() As String
        Dim stored = SettingsService.GetSetting("NetlifyToken")
        If stored = "" Then Return ""
        Try
            Return Encoding.UTF8.GetString(
                ProtectedData.Unprotect(Convert.FromBase64String(stored), Entropy, DataProtectionScope.CurrentUser))
        Catch
            Return ""     ' it was saved by a different Windows user, so it cannot be read here
        End Try
    End Function

    Public Function HasToken() As Boolean
        Return GetToken() <> ""
    End Function

    ' ---------- Which Netlify site? ----------
    ' By default the address you saved (for example https://uprise-agrovet.netlify.app).
    ' If Netlify says it cannot find the site, put the Site ID in the optional Site ID box.

    Private Function GetSiteId() As String
        Dim custom = SettingsService.GetSetting("NetlifySiteId").Trim()
        If custom <> "" Then Return custom

        Dim parsed As Uri = Nothing
        If System.Uri.TryCreate(PortalService.GetSiteUrl().Trim(), UriKind.Absolute, parsed) Then
            Return parsed.Host
        End If
        Return ""
    End Function

    ' ---------- Change detection (so closing the app only uploads when something changed) ----------

    Private Function ChangeSignature() As String
        Return Convert.ToString(ExecuteScalar(
            "SELECT (SELECT COALESCE(MAX(entry_id), 0) FROM credit_ledger) || '|' || " &
            "(SELECT COUNT(*) FROM farmers) || '|' || " &
            "(SELECT COALESCE(SUM(credit_limit), 0) FROM farmers) || '|' || " &
            "(SELECT COUNT(DISTINCT portal_token) FROM farmers)"))
    End Function

    Public Function PortalNeedsUpload() As Boolean
        Return ChangeSignature() <> SettingsService.GetSetting("PortalSignature")
    End Function

    ' ---------- Building the ZIP ----------

    Private Function BuildPortalZip(folder As String, zipPath As String) As Integer
        Dim count As Integer = 0
        Using fs As New FileStream(zipPath, FileMode.Create)
            Using zip As New ZipArchive(fs, ZipArchiveMode.Create)
                For Each filePath In Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
                    Dim ext = Path.GetExtension(filePath).ToLowerInvariant()
                    If Not UploadExtensions.Contains(ext) Then Continue For

                    Dim entryName = Path.GetRelativePath(folder, filePath).Replace("\"c, "/"c)
                    zip.CreateEntryFromFile(filePath, entryName, CompressionLevel.Optimal)
                    count += 1
                Next
            End Using
        End Using
        Return count
    End Function

    Private Function DescribeFailure(status As Integer) As String
        If status = 401 OrElse status = 403 Then
            Return "Netlify refused the token. Create a new token in Netlify (Applications > Personal access tokens) and save it again."
        ElseIf status = 404 Then
            Return "Netlify could not find the site. Copy the Site ID from Netlify (Project configuration > General) into the Site ID box."
        ElseIf status = 429 Then
            Return "Netlify says there were too many requests. Wait a few minutes and try again."
        End If
        Return "Netlify returned error " & status & "."
    End Function

    ' ---------- Upload ----------

    Public Function UploadPortal(ByRef message As String) As Boolean
        ' Allowed for the Admin, or for the scheduled job (nobody logged in)
        If AppSession.CurrentUserId > 0 AndAlso Not AppSession.IsAdmin Then
            message = "Only the Admin can upload the portal."
            Return False
        End If

        Dim folder = PortalService.GetPortalFolder()
        If Not PortalService.IsPortalFolder(folder) Then
            message = "Choose the portal folder first (it must contain index.html)."
            Return False
        End If

        Dim token = GetToken()
        If token = "" Then
            message = "No Netlify token is saved for this Windows user. Save your token first."
            Return False
        End If

        Dim siteId = GetSiteId()
        If siteId = "" Then
            message = "Save your portal's https:// address first."
            Return False
        End If

        Dim zipPath = Path.Combine(Path.GetTempPath(), "uprise-portal-" & Guid.NewGuid().ToString("N") & ".zip")
        Try
            Dim fileCount = BuildPortalZip(folder, zipPath)
            If fileCount = 0 Then
                message = "The portal folder has no files to upload."
                Return False
            End If

            Using client As New HttpClient()
                client.Timeout = TimeSpan.FromSeconds(90)
                Dim url = "https://api.netlify.com/api/v1/sites/" & Uri.EscapeDataString(siteId) & "/deploys"

                Using request As New HttpRequestMessage(HttpMethod.Post, url)
                    request.Headers.Authorization = New AuthenticationHeaderValue("Bearer", token)
                    Using content As New StreamContent(File.OpenRead(zipPath))
                        content.Headers.ContentType = New MediaTypeHeaderValue("application/zip")
                        request.Content = content

                        Using response = client.Send(request)
                            If Not response.IsSuccessStatusCode Then
                                message = DescribeFailure(CInt(response.StatusCode))
                                Return False
                            End If
                        End Using
                    End Using
                End Using
            End Using

            SettingsService.SetSetting("PortalSignature", ChangeSignature())

            Dim userId As Integer? = Nothing
            If AppSession.CurrentUserId > 0 Then userId = AppSession.CurrentUserId
            Audit.Write(userId, "PORTAL_UPLOADED", fileCount & " file(s) sent to Netlify")

            message = "Uploaded " & fileCount & " file(s) to Netlify. The site updates within a few seconds."
            Return True
        Catch ex As HttpRequestException
            message = "Could not reach Netlify. Check the internet connection and try again. (" & ex.Message & ")"
            Return False
        Catch ex As TaskCanceledException
            message = "Netlify did not answer in time. Check the internet connection and try again."
            Return False
        Catch ex As Exception
            message = "Upload failed: " & ex.Message
            Return False
        Finally
            Try
                If File.Exists(zipPath) Then File.Delete(zipPath)
            Catch
                ' the temporary file is cleaned up by Windows later
            End Try
        End Try
    End Function

    ' Prepares the farmers' files, then uploads them
    Public Function PublishAndUpload(ByRef message As String) As Boolean
        Dim publishMessage As String = ""
        If Not PortalService.Publish(publishMessage) Then
            message = publishMessage
            Return False
        End If

        Dim uploadMessage As String = ""
        Dim ok = UploadPortal(uploadMessage)
        message = If(ok, uploadMessage, "The files were prepared, but the upload failed: " & uploadMessage)
        Return ok
    End Function

End Module