Module UserService

    Public Function GetUsers() As DataTable
        Return GetTable(
            "SELECT user_id AS ID, username AS Username, role AS Role, " &
            "CASE is_active WHEN 1 THEN 'Active' ELSE 'Disabled' END AS Status " &
            "FROM users ORDER BY username")
    End Function

    ' Returns "" if OK, otherwise the problem
    Public Function ValidatePassword(password As String) As String
        If password Is Nothing OrElse password.Length < 8 Then
            Return "Password must be at least 8 characters."
        End If
        If Not password.Any(Function(c) Char.IsLetter(c)) OrElse Not password.Any(Function(c) Char.IsDigit(c)) Then
            Return "Password must contain at least one letter and one number."
        End If
        Return ""
    End Function

    ' Returns "" on success, otherwise an error message
    Public Function CreateUser(username As String, password As String, role As String) As String
        username = If(username, "").Trim()
        If username.Length < 3 Then Return "Username must be at least 3 characters."
        If role <> "Admin" AndAlso role <> "Cashier" Then Return "Choose a role."

        Dim passwordProblem = ValidatePassword(password)
        If passwordProblem <> "" Then Return passwordProblem

        Dim taken = Convert.ToInt32(ExecuteScalar(
            "SELECT COUNT(*) FROM users WHERE LOWER(username) = LOWER(@u)", Param("@u", username)))
        If taken > 0 Then Return "That username is already taken."

        Dim salt = PasswordHelper.NewSalt()
        Dim hash = PasswordHelper.HashPassword(password, salt)
        ExecuteNonQuery(
            "INSERT INTO users (username, password_hash, salt, role) VALUES (@u, @h, @s, @r)",
            Param("@u", username), Param("@h", hash), Param("@s", salt), Param("@r", role))

        Audit.Write(AppSession.CurrentUserId, "USER_CREATED", username & " (" & role & ")")
        Return ""
    End Function

    Public Function ResetPassword(userId As Integer, newPassword As String) As String
        If userId <= 0 Then Return "Select a user in the list first."

        Dim passwordProblem = ValidatePassword(newPassword)
        If passwordProblem <> "" Then Return passwordProblem

        Dim salt = PasswordHelper.NewSalt()
        Dim hash = PasswordHelper.HashPassword(newPassword, salt)
        ExecuteNonQuery(
            "UPDATE users SET password_hash = @h, salt = @s, failed_attempts = 0, locked_until = NULL WHERE user_id = @id",
            Param("@h", hash), Param("@s", salt), Param("@id", userId))

        Audit.Write(AppSession.CurrentUserId, "PASSWORD_RESET", "user_id " & userId)
        Return ""
    End Function

    Public Function SetActive(userId As Integer, active As Boolean) As String
        If userId <= 0 Then Return "Select a user in the list first."
        If Not active AndAlso userId = AppSession.CurrentUserId Then
            Return "You cannot disable your own account."
        End If

        ExecuteNonQuery("UPDATE users SET is_active = @a WHERE user_id = @id",
                        Param("@a", If(active, 1, 0)), Param("@id", userId))

        Audit.Write(AppSession.CurrentUserId, If(active, "USER_ENABLED", "USER_DISABLED"), "user_id " & userId)
        Return ""
    End Function
    ' Creates the login if it is missing, or sets its password if it exists (and unlocks it)
    Public Sub EnsureLogin(username As String, password As String, role As String)
        Dim salt = PasswordHelper.NewSalt()
        Dim hash = PasswordHelper.HashPassword(password, salt)

        Dim exists = Convert.ToInt32(ExecuteScalar(
            "SELECT COUNT(*) FROM users WHERE LOWER(username) = LOWER(@u)", Param("@u", username)))

        If exists > 0 Then
            ExecuteNonQuery(
                "UPDATE users SET password_hash = @h, salt = @s, role = @r, is_active = 1, " &
                "failed_attempts = 0, locked_until = NULL WHERE LOWER(username) = LOWER(@u)",
                Param("@h", hash), Param("@s", salt), Param("@r", role), Param("@u", username))
        Else
            ExecuteNonQuery(
                "INSERT INTO users (username, password_hash, salt, role) VALUES (@u, @h, @s, @r)",
                Param("@u", username), Param("@h", hash), Param("@s", salt), Param("@r", role))
        End If
    End Sub

    ' Standard logins: admin / admin@123 and cashier / cashier@123
    Public Function SetStandardLogins() As String
        If Not AppSession.IsAdmin Then Return "Only the Admin can do this."

        EnsureLogin("admin", "admin@123", "Admin")
        EnsureLogin("cashier", "cashier@123", "Cashier")
        Audit.Write(AppSession.CurrentUserId, "STANDARD_LOGINS_SET", "admin and cashier")
        Return ""
    End Function

End Module