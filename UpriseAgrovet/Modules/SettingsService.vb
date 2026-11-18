Imports System.IO

Module SettingsService

    ' A tiny settings file next to the database, one "key=value" per line
    Private ReadOnly SettingsPath As String =
        Path.Combine(Path.GetDirectoryName(Database.DbPath), "settings.txt")

    Private Function ReadAll() As Dictionary(Of String, String)
        Dim d As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        If Not File.Exists(SettingsPath) Then Return d
        For Each line In File.ReadAllLines(SettingsPath)
            Dim i = line.IndexOf("="c)
            If i > 0 Then d(line.Substring(0, i).Trim()) = line.Substring(i + 1).Trim()
        Next
        Return d
    End Function

    Public Function GetSetting(key As String, Optional defaultValue As String = "") As String
        Dim d = ReadAll()
        Return If(d.ContainsKey(key), d(key), defaultValue)
    End Function

    Public Sub SetSetting(key As String, value As String)
        Dim d = ReadAll()
        d(key) = value
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath))
        File.WriteAllLines(SettingsPath, d.Select(Function(kv) kv.Key & "=" & kv.Value))
    End Sub

End Module