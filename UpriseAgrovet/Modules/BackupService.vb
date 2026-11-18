Imports System.Globalization
Imports System.IO
Imports Microsoft.Data.Sqlite

Module BackupService

    Private Const KeepBackups As Integer = 60     ' older ones are deleted automatically
    Private Const TimeFormat As String = "yyyy-MM-dd HH:mm:ss"

    Public Function GetBackupFolder() As String
        Dim saved = SettingsService.GetSetting("BackupFolder")
        If saved <> "" Then Return saved
        Return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "UpriseAgrovetBackups")
    End Function

    Public Sub SetBackupFolder(folder As String)
        SettingsService.SetSetting("BackupFolder", folder)
    End Sub

    ' Makes a safe copy of the database. Works even while the app is running.
    ' Returns True on success; "message" says what happened either way.
    Public Function RunBackup(reason As String, ByRef message As String) As Boolean
        Try
            Dim folder = GetBackupFolder()
            Directory.CreateDirectory(folder)

            Dim fileName = "agrovet-" & DateTime.Now.ToString("yyyy-MM-dd-HHmmss") & ".db"
            Dim target = Path.Combine(folder, fileName)

            ' SQLite's own backup routine (not a plain file copy, so it is consistent)
            Using source As New SqliteConnection("Data Source=" & Database.DbPath)
                source.Open()
                Using destination As New SqliteConnection("Data Source=" & target)
                    destination.Open()
                    source.BackupDatabase(destination)
                End Using
            End Using

            ' Check that the copy is healthy before trusting it
            Dim check As String = ""
            Using verify As New SqliteConnection("Data Source=" & target & ";Mode=ReadOnly")
                verify.Open()
                Using cmd = verify.CreateCommand()
                    cmd.CommandText = "PRAGMA integrity_check"
                    check = Convert.ToString(cmd.ExecuteScalar())
                End Using
            End Using
            SqliteConnection.ClearAllPools()     ' lets Windows release the files

            If check <> "ok" Then
                File.Delete(target)
                message = "The backup failed its safety check and was discarded."
                Return False
            End If

            PruneOldBackups(folder)
            SettingsService.SetSetting("LastBackup", DateTime.Now.ToString(TimeFormat, CultureInfo.InvariantCulture))

            Dim userId As Integer? = Nothing
            If AppSession.CurrentUserId > 0 Then userId = AppSession.CurrentUserId
            Audit.Write(userId, "BACKUP", reason & ": " & fileName)

            message = "Backup saved: " & target
            Return True
        Catch ex As Exception
            message = "Backup failed: " & ex.Message
            Return False
        End Try
    End Function

    Private Sub PruneOldBackups(folder As String)
        Dim files = New DirectoryInfo(folder).GetFiles("agrovet-*.db").
            OrderByDescending(Function(f) f.Name).ToList()
        For i = KeepBackups To files.Count - 1
            Try
                files(i).Delete()
            Catch
                ' ignore a file that is locked right now; it will be removed next time
            End Try
        Next
    End Sub

    Public Function ListBackups() As DataTable
        Dim dt As New DataTable()
        dt.Columns.Add("File", GetType(String))
        dt.Columns.Add("Saved", GetType(String))
        dt.Columns.Add("SizeKB", GetType(Integer))

        Dim folder = GetBackupFolder()
        If Directory.Exists(folder) Then
            For Each fi In New DirectoryInfo(folder).GetFiles("agrovet-*.db").OrderByDescending(Function(f) f.Name)
                dt.Rows.Add(fi.Name, fi.LastWriteTime.ToString("yyyy-MM-dd HH:mm"), CInt(fi.Length \ 1024))
            Next
        End If
        Return dt
    End Function

    Private Function LastBackupTime() As DateTime?
        Dim t As DateTime
        If DateTime.TryParseExact(SettingsService.GetSetting("LastBackup"), TimeFormat,
                                  CultureInfo.InvariantCulture, DateTimeStyles.None, t) Then
            Return t
        End If
        Return Nothing
    End Function

    Public Function BackedUpToday() As Boolean
        Dim t = LastBackupTime()
        Return t.HasValue AndAlso t.Value.Date = DateTime.Today
    End Function

    Public Function MinutesSinceLastBackup() As Double
        Dim t = LastBackupTime()
        If Not t.HasValue Then Return Double.MaxValue
        Return (DateTime.Now - t.Value).TotalMinutes
    End Function

    Public Function LastBackupText() As String
        Dim t = LastBackupTime()
        If Not t.HasValue Then Return "Never"
        Return t.Value.ToString("yyyy-MM-dd HH:mm")
    End Function

End Module