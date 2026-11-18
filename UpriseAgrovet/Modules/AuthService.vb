Imports System.Globalization

Module AuthService

    Private Const MaxAttempts As Integer = 5
    Private Const LockMinutes As Integer = 5
    Private Const TimeFormat As String = "yyyy-MM-dd HH:mm:ss"

    Public Function TryLogin(username As String, password As String, ByRef message As String) As Boolean
        Dim dt = GetTable("SELECT * FROM users WHERE username = @u", Param("@u", username))

        If dt.Rows.Count = 0 Then
            Audit.Write(Nothing, "LOGIN_FAILED", "Unknown username: " & username)
            message = "Invalid username or password."
            Return False
        End If

        Dim r = dt.Rows(0)
        Dim userId = Convert.ToInt32(r("user_id"))

        If Convert.ToInt32(r("is_active")) = 0 Then
            Audit.Write(userId, "LOGIN_BLOCKED", "Disabled account")
            message = "This account is disabled. Contact the owner."
            Return False
        End If

        If Not IsDBNull(r("locked_until")) Then
            Dim lockedUntil = DateTime.ParseExact(r("locked_until").ToString(), TimeFormat, CultureInfo.InvariantCulture)
            If lockedUntil > DateTime.Now Then
                message = $"Account locked. Try again after {lockedUntil:HH:mm}."
                Return False
            End If
        End If

        If PasswordHelper.VerifyPassword(password, r("salt").ToString(), r("password_hash").ToString()) Then
            ExecuteNonQuery("UPDATE users SET failed_attempts = 0, locked_until = NULL WHERE user_id = @id",
                            Param("@id", userId))
            AppSession.CurrentUserId = userId
            AppSession.CurrentUsername = r("username").ToString()
            AppSession.CurrentRole = r("role").ToString()
            Audit.Write(userId, "LOGIN")
            Return True
        End If

        ' Wrong password
        Dim attempts = Convert.ToInt32(r("failed_attempts")) + 1
        If attempts >= MaxAttempts Then
            Dim until = DateTime.Now.AddMinutes(LockMinutes).ToString(TimeFormat, CultureInfo.InvariantCulture)
            ExecuteNonQuery("UPDATE users SET failed_attempts = 0, locked_until = @t WHERE user_id = @id",
                            Param("@t", until), Param("@id", userId))
            Audit.Write(userId, "LOCKOUT", $"Locked for {LockMinutes} minutes")
            message = $"Too many failed attempts. Account locked for {LockMinutes} minutes."
        Else
            ExecuteNonQuery("UPDATE users SET failed_attempts = @a WHERE user_id = @id",
                            Param("@a", attempts), Param("@id", userId))
            Audit.Write(userId, "LOGIN_FAILED", "Wrong password")
            message = "Invalid username or password."
        End If
        Return False
    End Function

End Module