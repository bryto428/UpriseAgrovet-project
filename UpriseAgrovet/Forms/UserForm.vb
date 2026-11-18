Public Class UsersForm
    Inherits Form

    Private ReadOnly dgv As New DataGridView()
    Private ReadOnly txtUser As New TextBox()
    Private ReadOnly txtPass As New TextBox()
    Private ReadOnly cboRole As New ComboBox()
    Private ReadOnly lblMsg As New Label()
    Private WithEvents btnAdd As New Button()
    Private WithEvents btnReset As New Button()
    Private WithEvents btnToggle As New Button()
    Private WithEvents btnStandard As New Button()

    Public Sub New()
        Text = "Users"
        StartPosition = FormStartPosition.CenterParent
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        ClientSize = New Size(720, 500)

        ' The grid fills the space left under the input panel (add it first)
        dgv.Dock = DockStyle.Fill
        dgv.ReadOnly = True
        dgv.AllowUserToAddRows = False
        dgv.AllowUserToDeleteRows = False
        dgv.MultiSelect = False
        dgv.RowHeadersVisible = False
        dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect
        dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        Controls.Add(dgv)

        Dim panel As New Panel With {.Dock = DockStyle.Top, .Height = 165}
        Controls.Add(panel)

        AddLabel(panel, "Username", 15, 18)
        txtUser.SetBounds(100, 15, 180, 25)

        AddLabel(panel, "Password", 15, 53)
        txtPass.SetBounds(100, 50, 180, 25)
        txtPass.UseSystemPasswordChar = True

        AddLabel(panel, "Role", 300, 18)
        cboRole.SetBounds(345, 15, 140, 25)
        cboRole.DropDownStyle = ComboBoxStyle.DropDownList
        cboRole.Items.Add("Cashier")
        cboRole.Items.Add("Admin")
        cboRole.SelectedIndex = 0

        btnAdd.Text = "Add user"
        btnAdd.SetBounds(510, 13, 190, 28)
        btnReset.Text = "Reset password of selected"
        btnReset.SetBounds(510, 47, 190, 28)
        btnToggle.Text = "Enable / Disable selected"
        btnToggle.SetBounds(510, 81, 190, 28)
        btnStandard.Text = "Set standard logins (admin, cashier)"
        btnStandard.SetBounds(510, 115, 190, 28)

        Dim hint As New Label With {
            .Text = "Password: 8+ characters with letters and numbers." & vbCrLf &
                    "To reset: select a user, type the new password, click Reset.",
            .ForeColor = Color.DimGray, .Left = 15, .Top = 82, .AutoSize = True}
        lblMsg.SetBounds(15, 125, 480, 36)

        panel.Controls.Add(txtUser)
        panel.Controls.Add(txtPass)
        panel.Controls.Add(cboRole)
        panel.Controls.Add(btnAdd)
        panel.Controls.Add(btnReset)
        panel.Controls.Add(btnToggle)
        panel.Controls.Add(btnStandard)
        panel.Controls.Add(hint)
        panel.Controls.Add(lblMsg)

        LoadUsers()
    End Sub

    Private Shared Sub AddLabel(parent As Control, caption As String, x As Integer, y As Integer)
        parent.Controls.Add(New Label With {.Text = caption, .Left = x, .Top = y, .AutoSize = True})
    End Sub

    Private Sub LoadUsers()
        dgv.DataSource = UserService.GetUsers()
    End Sub

    Private Function SelectedUserId() As Integer
        If dgv.CurrentRow Is Nothing Then Return 0
        Return Convert.ToInt32(dgv.CurrentRow.Cells("ID").Value)
    End Function

    Private Sub ShowResult(problem As String, successText As String)
        If problem = "" Then
            lblMsg.ForeColor = Color.DarkGreen
            lblMsg.Text = successText
        Else
            lblMsg.ForeColor = Color.Firebrick
            lblMsg.Text = problem
        End If
    End Sub

    Private Sub btnAdd_Click(sender As Object, e As EventArgs) Handles btnAdd.Click
        Dim problem = UserService.CreateUser(txtUser.Text, txtPass.Text, Convert.ToString(cboRole.SelectedItem))
        ShowResult(problem, "User added.")
        If problem = "" Then
            txtUser.Clear()
            txtPass.Clear()
            LoadUsers()
        End If
    End Sub

    Private Sub btnReset_Click(sender As Object, e As EventArgs) Handles btnReset.Click
        Dim problem = UserService.ResetPassword(SelectedUserId(), txtPass.Text)
        ShowResult(problem, "Password changed. The account is also unlocked.")
        If problem = "" Then txtPass.Clear()
    End Sub

    Private Sub btnToggle_Click(sender As Object, e As EventArgs) Handles btnToggle.Click
        If dgv.CurrentRow Is Nothing Then
            ShowResult("Select a user in the list first.", "")
            Return
        End If
        Dim isActive = Convert.ToString(dgv.CurrentRow.Cells("Status").Value) = "Active"
        Dim problem = UserService.SetActive(SelectedUserId(), Not isActive)
        ShowResult(problem, If(isActive, "User disabled.", "User enabled."))
        If problem = "" Then LoadUsers()
    End Sub

    Private Sub btnStandard_Click(sender As Object, e As EventArgs) Handles btnStandard.Click
        Dim answer = MessageBox.Show(
            "This sets the password of 'admin' to admin@123 and of 'cashier' to cashier@123 " &
            "(creating the accounts if they are missing). Continue?",
            "Standard logins", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
        If answer <> DialogResult.Yes Then Return

        Dim problem = UserService.SetStandardLogins()
        ShowResult(problem, "Standard logins set: admin / admin@123 and cashier / cashier@123.")
        If problem = "" Then LoadUsers()
    End Sub

End Class