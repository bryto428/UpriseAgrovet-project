<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class MainForm
    Inherits System.Windows.Forms.Form

    'Form overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()> _
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    'Required by the Windows Form Designer
    Private components As System.ComponentModel.IContainer

    'NOTE: The following procedure is required by the Windows Form Designer
    'It can be modified using the Windows Form Designer.  
    'Do not modify it using the code editor.
    <System.Diagnostics.DebuggerStepThrough()> _
    Private Sub InitializeComponent()
        MenuStrip1 = New MenuStrip()
        MenuStrip2 = New MenuStrip()
        mnuSales = New ToolStripMenuItem()
        mnuStock = New ToolStripMenuItem()
        mnuFarmers = New ToolStripMenuItem()
        mnuReports = New ToolStripMenuItem()
        mnuProfit = New ToolStripMenuItem()
        mnuUsers = New ToolStripMenuItem()
        mnuLogout = New ToolStripMenuItem()
        lblWelcome = New Label()
        MenuStrip2.SuspendLayout()
        SuspendLayout()
        ' 
        ' MenuStrip1
        ' 
        MenuStrip1.Location = New Point(0, 24)
        MenuStrip1.Name = "MenuStrip1"
        MenuStrip1.Size = New Size(800, 24)
        MenuStrip1.TabIndex = 0
        MenuStrip1.Text = "MenuStrip1"
        ' 
        ' MenuStrip2
        ' 
        MenuStrip2.Items.AddRange(New ToolStripItem() {mnuSales, mnuStock, mnuFarmers, mnuReports, mnuUsers, mnuLogout})
        MenuStrip2.Location = New Point(0, 0)
        MenuStrip2.Name = "MenuStrip2"
        MenuStrip2.Size = New Size(800, 24)
        MenuStrip2.TabIndex = 1
        MenuStrip2.Text = "MenuStrip2"
        ' 
        ' mnuSales
        ' 
        mnuSales.Name = "mnuSales"
        mnuSales.Size = New Size(45, 20)
        mnuSales.Text = "Sales"
        ' 
        ' mnuStock
        ' 
        mnuStock.Name = "mnuStock"
        mnuStock.Size = New Size(121, 20)
        mnuStock.Text = "Products and Stock"
        ' 
        ' mnuFarmers
        ' 
        mnuFarmers.Name = "mnuFarmers"
        mnuFarmers.Size = New Size(119, 20)
        mnuFarmers.Text = "Farmers and Credit"
        ' 
        ' mnuReports
        ' 
        mnuReports.DropDownItems.AddRange(New ToolStripItem() {mnuProfit})
        mnuReports.Name = "mnuReports"
        mnuReports.Size = New Size(59, 20)
        mnuReports.Text = "Reports"
        ' 
        ' mnuProfit
        ' 
        mnuProfit.Name = "mnuProfit"
        mnuProfit.Size = New Size(141, 22)
        mnuProfit.Text = "Profit Report"
        ' 
        ' mnuUsers
        ' 
        mnuUsers.Name = "mnuUsers"
        mnuUsers.Size = New Size(47, 20)
        mnuUsers.Text = "Users"
        ' 
        ' mnuLogout
        ' 
        mnuLogout.Name = "mnuLogout"
        mnuLogout.Size = New Size(57, 20)
        mnuLogout.Text = "Logout"
        ' 
        ' lblWelcome
        ' 
        lblWelcome.AutoSize = True
        lblWelcome.Location = New Point(448, 57)
        lblWelcome.Name = "lblWelcome"
        lblWelcome.Size = New Size(41, 15)
        lblWelcome.TabIndex = 2
        lblWelcome.Text = "Label1"
        ' 
        ' MainForm
        ' 
        AutoScaleDimensions = New SizeF(7.0F, 15.0F)
        AutoScaleMode = AutoScaleMode.Font
        ClientSize = New Size(800, 450)
        Controls.Add(lblWelcome)
        Controls.Add(MenuStrip1)
        Controls.Add(MenuStrip2)
        MainMenuStrip = MenuStrip1
        Name = "MainForm"
        Text = "Uprise Agrovet"
        WindowState = FormWindowState.Maximized
        MenuStrip2.ResumeLayout(False)
        MenuStrip2.PerformLayout()
        ResumeLayout(False)
        PerformLayout()
        Me.BackColor = Color.FromArgb(226, 208, 182)
    End Sub

    Friend WithEvents MenuStrip1 As MenuStrip
    Friend WithEvents MenuStrip2 As MenuStrip
    Friend WithEvents mnuSales As ToolStripMenuItem
    Friend WithEvents lblWelcome As Label
    Friend WithEvents mnuStock As ToolStripMenuItem
    Friend WithEvents mnuFarmers As ToolStripMenuItem
    Friend WithEvents mnuReports As ToolStripMenuItem
    Friend WithEvents mnuProfit As ToolStripMenuItem
    Friend WithEvents mnuUsers As ToolStripMenuItem
    Friend WithEvents mnuLogout As ToolStripMenuItem
End Class
