Module Audit
    ' userId can be Nothing (e.g. a failed login for an unknown username)
    Public Sub Write(userId As Integer?, action As String, Optional details As String = "")
        ExecuteNonQuery(
            "INSERT INTO audit_log (user_id, action, details) VALUES (@u, @a, @d)",
            Param("@u", userId), Param("@a", action), Param("@d", details))
    End Sub
End Module