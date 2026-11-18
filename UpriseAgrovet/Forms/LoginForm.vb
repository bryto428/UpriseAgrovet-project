Public Class LoginForm

    Private Sub btnLogin_Click(sender As Object, e As EventArgs) Handles btnLogin.Click
        If String.IsNullOrWhiteSpace(txtUsername.Text) OrElse String.IsNullOrEmpty(txtPassword.Text) Then
            lblMessage.Text = "Enter your username and password."
            Return
        End If

        Dim msg As String = ""
        If AuthService.TryLogin(txtUsername.Text.Trim(), txtPassword.Text, msg) Then
            Me.DialogResult = DialogResult.OK
            Me.Close()
        Else
            lblMessage.Text = msg
            txtPassword.Clear()
            txtPassword.Focus()
        End If
    End Sub
    Private Sub LoginForm_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Theme.AddBanner(Me, "UPRISE AGROVET", "Stock, Sales and Farmer Credit Management System")
        Theme.Apply(Me)
    End Sub
End Class