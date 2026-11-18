Imports System.IO

' Colours that match the business (the same green as the farmer portal).
' Change the numbers below to change the look of the whole program.
Public Class BrandColorTable
    Inherits ProfessionalColorTable

    Public Overrides ReadOnly Property MenuItemSelected As Color
        Get
            Return Theme.DarkGreen
        End Get
    End Property

    Public Overrides ReadOnly Property MenuItemSelectedGradientBegin As Color
        Get
            Return Theme.DarkGreen
        End Get
    End Property

    Public Overrides ReadOnly Property MenuItemSelectedGradientEnd As Color
        Get
            Return Theme.DarkGreen
        End Get
    End Property

    Public Overrides ReadOnly Property MenuItemPressedGradientBegin As Color
        Get
            Return Theme.DarkGreen
        End Get
    End Property

    Public Overrides ReadOnly Property MenuItemPressedGradientMiddle As Color
        Get
            Return Theme.DarkGreen
        End Get
    End Property

    Public Overrides ReadOnly Property MenuItemPressedGradientEnd As Color
        Get
            Return Theme.DarkGreen
        End Get
    End Property

    Public Overrides ReadOnly Property MenuStripGradientBegin As Color
        Get
            Return Theme.Green
        End Get
    End Property

    Public Overrides ReadOnly Property MenuStripGradientEnd As Color
        Get
            Return Theme.Green
        End Get
    End Property

    Public Overrides ReadOnly Property MenuItemBorder As Color
        Get
            Return Theme.Gold
        End Get
    End Property

    Public Overrides ReadOnly Property ToolStripDropDownBackground As Color
        Get
            Return Theme.LightGreen
        End Get
    End Property
End Class

Module Theme

    Public ReadOnly Green As Color = Color.FromArgb(46, 107, 58)         ' main brand green
    Public ReadOnly DarkGreen As Color = Color.FromArgb(31, 77, 41)      ' hover and pressed
    Public ReadOnly LightGreen As Color = Color.FromArgb(238, 244, 238)  ' window background
    Public ReadOnly Gold As Color = Color.FromArgb(201, 162, 39)         ' harvest-gold accent stripe

    ' Styles a window and everything inside it: background, buttons, text boxes, menu and tables
    Public Sub Apply(parent As Control)
        If TypeOf parent Is Form Then
            parent.BackColor = LightGreen
        End If

        For Each c As Control In parent.Controls
            If TypeOf c Is Button Then
                StyleButton(CType(c, Button))
            ElseIf TypeOf c Is TextBox Then
                CType(c, TextBox).BorderStyle = BorderStyle.FixedSingle
            ElseIf TypeOf c Is MenuStrip Then
                StyleMenu(CType(c, MenuStrip))
            ElseIf TypeOf c Is DataGridView Then
                StyleGrid(CType(c, DataGridView))
            End If

            If c.HasChildren Then Apply(c)
        Next
    End Sub

    Private Sub StyleButton(b As Button)
        b.UseVisualStyleBackColor = False
        b.FlatStyle = FlatStyle.Flat
        b.FlatAppearance.BorderSize = 0
        b.FlatAppearance.MouseOverBackColor = DarkGreen
        b.FlatAppearance.MouseDownBackColor = DarkGreen
        b.BackColor = Green
        b.ForeColor = Color.White
        b.Cursor = Cursors.Hand
    End Sub

    Private Sub StyleMenu(m As MenuStrip)
        m.Renderer = New ToolStripProfessionalRenderer(New BrandColorTable()) With {.RoundedEdges = False}
        m.BackColor = Green
        m.ForeColor = Color.White
        m.Font = New Font("Segoe UI", 10.0F)
        m.Padding = New Padding(6, 4, 0, 4)
        For Each item As ToolStripItem In m.Items
            item.ForeColor = Color.White
        Next
    End Sub

    Private Sub StyleGrid(g As DataGridView)
        g.EnableHeadersVisualStyles = False
        g.ColumnHeadersDefaultCellStyle.BackColor = Green
        g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White
        g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Green
        g.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.White
        g.AlternatingRowsDefaultCellStyle.BackColor = LightGreen
        g.DefaultCellStyle.SelectionBackColor = Green
        g.DefaultCellStyle.SelectionForeColor = Color.White
    End Sub

    ' A green banner with the shop name across the top of a window (used on the login window).
    ' If a file called logo.png is next to the program, it is shown at the left of the banner.
    Public Sub AddBanner(form As Form, title As String, tagline As String)
        Const BannerHeight As Integer = 80

        Dim banner As New Panel With {.Dock = DockStyle.Top, .Height = BannerHeight, .BackColor = Green}

        ' Move what is already on the window down and make the window taller
        For Each c As Control In form.Controls
            If c.Dock = DockStyle.None Then c.Top += BannerHeight
        Next
        form.ClientSize = New Size(form.ClientSize.Width, form.ClientSize.Height + BannerHeight)

        Dim textLeft As Integer = 20
        Dim logoPath = Path.Combine(Application.StartupPath, "logo.png")
        If File.Exists(logoPath) Then
            Dim pic As New PictureBox With {
                .SizeMode = PictureBoxSizeMode.Zoom, .Left = 14, .Top = 8, .Width = 64, .Height = 60}
            Using original = Image.FromFile(logoPath)
                pic.Image = New Bitmap(original)
            End Using
            banner.Controls.Add(pic)
            textLeft = 88
        End If

        banner.Controls.Add(New Label With {
            .Text = title, .AutoSize = True, .Left = textLeft, .Top = 12,
            .Font = New Font("Segoe UI", 18.0F, FontStyle.Bold), .ForeColor = Color.White})
        banner.Controls.Add(New Label With {
            .Text = tagline, .AutoSize = True, .Left = textLeft + 2, .Top = 50,
            .Font = New Font("Segoe UI", 9.5F), .ForeColor = Color.FromArgb(214, 232, 216)})
        banner.Controls.Add(New Panel With {.Dock = DockStyle.Bottom, .Height = 4, .BackColor = Gold})

        form.Controls.Add(banner)
        banner.SendToBack()
    End Sub

    ' A thin green strip with a line of text along the bottom of a window (used on the main window)
    Public Sub AddFooter(form As Form, text As String)
        Dim footer As New Panel With {.Dock = DockStyle.Bottom, .Height = 28, .BackColor = Green}
        footer.Controls.Add(New Label With {
            .Text = text, .AutoSize = True, .Left = 12, .Top = 6, .ForeColor = Color.White})
        form.Controls.Add(footer)
    End Sub

End Module