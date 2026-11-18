Imports System.Globalization
Imports System.IO
Imports System.Security.Cryptography
Imports System.Text
Imports System.Text.Json
Imports System.Text.RegularExpressions

Module PortalService

    Public Function GetPortalFolder() As String
        Return SettingsService.GetSetting("PortalFolder")
    End Function

    Public Function GetSiteUrl() As String
        Return SettingsService.GetSetting("PortalUrl")
    End Function

    ' The chosen folder must really be the portal (it must contain index.html)
    Public Function IsPortalFolder(folder As String) As Boolean
        Return folder <> "" AndAlso Directory.Exists(folder) AndAlso File.Exists(Path.Combine(folder, "index.html"))
    End Function

    Public Function IsConfigured() As Boolean
        Return IsPortalFolder(GetPortalFolder())
    End Function

    ' 32 random letters/numbers = 128 bits: impossible to guess
    Private Function NewToken() As String
        Return Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant()
    End Function

    Private Sub EnsureTokens()
        Dim missing = GetTable("SELECT farmer_id FROM farmers WHERE portal_token IS NULL OR portal_token = ''")
        For Each r As DataRow In missing.Rows
            ExecuteNonQuery("UPDATE farmers SET portal_token = @t WHERE farmer_id = @id",
                            Param("@t", NewToken()), Param("@id", Convert.ToInt32(r("farmer_id"))))
        Next
    End Sub

    ' Gives one farmer a new link; the old link stops working after the next publish and upload
    Public Function RegenerateToken(farmerId As Integer) As String
        If Not AppSession.IsAdmin Then Return "Only the Admin can change farmer links."
        If farmerId <= 0 Then Return "Select a farmer in the list first."

        ExecuteNonQuery("UPDATE farmers SET portal_token = @t WHERE farmer_id = @id",
                        Param("@t", NewToken()), Param("@id", farmerId))
        Audit.Write(AppSession.CurrentUserId, "PORTAL_LINK_CHANGED", "farmer_id " & farmerId)
        Return ""
    End Function

    ' Writes data\<token>.json for every farmer inside the portal folder.
    ' Only the farmer's FIRST NAME, balance, limit and last 10 entries are published. No phone number.
    Public Function Publish(ByRef message As String) As Boolean
        ' Allowed for the Admin, or for the scheduled job (nobody logged in)
        If AppSession.CurrentUserId > 0 AndAlso Not AppSession.IsAdmin Then
            message = "Only the Admin can publish the portal."
            Return False
        End If

        Dim folder = GetPortalFolder()
        If Not IsPortalFolder(folder) Then
            message = "Choose the portal folder first (it must contain index.html)."
            Return False
        End If

        Try
            EnsureTokens()

            ' Only the .json files inside OUR data folder are ever removed
            Dim dataFolder = Path.Combine(folder, "data")
            If Directory.Exists(dataFolder) Then
                For Each oldFile In Directory.GetFiles(dataFolder, "*.json")
                    File.Delete(oldFile)
                Next
            Else
                Directory.CreateDirectory(dataFolder)
            End If

            Dim tokenById As New Dictionary(Of Integer, String)
            For Each t As DataRow In GetTable("SELECT farmer_id, portal_token FROM farmers").Rows
                tokenById(Convert.ToInt32(t("farmer_id"))) = Convert.ToString(t("portal_token"))
            Next

            Dim count As Integer = 0
            For Each f As DataRow In FarmerService.GetFarmers().Rows
                Dim id = Convert.ToInt32(f("ID"))
                Dim token As String = Nothing
                If Not tokenById.TryGetValue(id, token) OrElse Not Regex.IsMatch(token, "^[a-f0-9]{32}$") Then Continue For

                Dim fullName = Convert.ToString(f("Name"))
                Dim parts = fullName.Split(" "c, StringSplitOptions.RemoveEmptyEntries)
                Dim firstName = If(parts.Length > 0, parts(0), fullName)

                Dim history As New List(Of Dictionary(Of String, Object))
                Dim ledger = FarmerService.GetLedger(id)
                For i = 0 To Math.Min(9, ledger.Rows.Count - 1)
                    Dim entryDate = Convert.ToString(ledger.Rows(i)("Date"))
                    If entryDate.Length >= 10 Then entryDate = entryDate.Substring(0, 10)

                    Dim entry As New Dictionary(Of String, Object)
                    entry("date") = entryDate
                    entry("type") = Convert.ToString(ledger.Rows(i)("Type"))
                    entry("amount") = Convert.ToDecimal(ledger.Rows(i)("Amount"))
                    history.Add(entry)
                Next

                Dim doc As New Dictionary(Of String, Object)
                doc("shop") = "Uprise Agrovet"
                doc("name") = firstName
                doc("balance") = Convert.ToDecimal(f("Balance"))
                doc("limit") = Convert.ToDecimal(f("CreditLimit"))
                doc("updated") = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                doc("history") = history

                File.WriteAllText(Path.Combine(dataFolder, token & ".json"),
                                  JsonSerializer.Serialize(doc), New UTF8Encoding(False))
                count += 1
            Next

            Dim userId As Integer? = Nothing
            If AppSession.CurrentUserId > 0 Then userId = AppSession.CurrentUserId
            Audit.Write(userId, "PORTAL_PUBLISHED", count & " farmer file(s)")

            message = "Prepared " & count & " farmer file(s). Now upload the portal folder to your web host."
            Return True
        Catch ex As Exception
            message = "Publishing failed: " & ex.Message
            Return False
        End Try
    End Function

    Private Function Csv(value As String) As String
        Return """" & If(value, "").Replace("""", """""") & """"
    End Function

    ' A list of every farmer's personal link with a ready-to-send SMS.
    ' This file contains the secret links, so it must NEVER be inside the portal folder.
    Public Function ExportLinks(filePath As String, ByRef message As String) As Boolean
        If Not AppSession.IsAdmin Then
            message = "Only the Admin can export farmer links."
            Return False
        End If

        Dim baseUrl = GetSiteUrl().Trim().TrimEnd("/"c)
        If Not baseUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) Then
            message = "Save your portal's https:// address first."
            Return False
        End If

        Dim folder = GetPortalFolder()
        If folder <> "" Then
            Dim folderFull = Path.GetFullPath(folder).TrimEnd("\"c) & "\"
            If Path.GetFullPath(filePath).StartsWith(folderFull, StringComparison.OrdinalIgnoreCase) Then
                message = "Save this file OUTSIDE the portal folder. It must never be uploaded."
                Return False
            End If
        End If

        Try
            EnsureTokens()
            Dim sb As New StringBuilder()
            sb.AppendLine("Name,Phone,Link,Message")

            For Each r As DataRow In GetTable("SELECT name, phone, portal_token FROM farmers ORDER BY name").Rows
                Dim fullName = Convert.ToString(r("name"))
                Dim parts = fullName.Split(" "c, StringSplitOptions.RemoveEmptyEntries)
                Dim firstName = If(parts.Length > 0, parts(0), fullName)
                Dim link = baseUrl & "/?t=" & Convert.ToString(r("portal_token"))
                Dim sms = "Dear " & firstName & ", you can check your Uprise Agrovet account balance here: " & link

                sb.AppendLine(Csv(fullName) & "," & Csv(Convert.ToString(r("phone"))) & "," & Csv(link) & "," & Csv(sms))
            Next

            File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8)
            Audit.Write(AppSession.CurrentUserId, "PORTAL_LINKS_EXPORT", "")
            message = "Saved the farmer links to " & filePath
            Return True
        Catch ex As Exception
            message = "Export failed: " & ex.Message
            Return False
        End Try
    End Function

    ' Link and SMS text for ONE farmer. Any staff member may use this.
    Public Function GetFarmerShare(farmerId As Integer, ByRef link As String,
                                   ByRef sms As String, ByRef phoneIntl As String) As String
        Dim baseUrl = GetSiteUrl().Trim().TrimEnd("/"c)
        If Not baseUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) Then
            Return "The Admin must save the portal's https:// address first (Backup and Portal)."
        End If

        EnsureTokens()
        Dim dt = GetTable("SELECT name, phone, portal_token FROM farmers WHERE farmer_id = @id",
                          Param("@id", farmerId))
        If dt.Rows.Count = 0 Then Return "Select a farmer in the list first."

        Dim fullName = Convert.ToString(dt.Rows(0)("name"))
        Dim phone = Convert.ToString(dt.Rows(0)("phone"))
        Dim parts = fullName.Split(" "c, StringSplitOptions.RemoveEmptyEntries)
        Dim firstName = If(parts.Length > 0, parts(0), fullName)

        link = baseUrl & "/?t=" & Convert.ToString(dt.Rows(0)("portal_token"))
        sms = "Dear " & firstName & ", you can check your Uprise Agrovet account balance here: " & link
        phoneIntl = "254" & phone.Substring(1)      ' 0712345678 becomes 254712345678

        Audit.Write(AppSession.CurrentUserId, "PORTAL_LINK_SHARED", fullName)
        Return ""
    End Function

End Module