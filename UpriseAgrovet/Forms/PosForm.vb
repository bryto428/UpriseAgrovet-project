Public Class PosForm
    Inherits Form

    Private ReadOnly txtSearch As New TextBox()
    Private ReadOnly gridProducts As DataGridView = MakeGrid()
    Private ReadOnly numQty As New NumericUpDown()
    Private ReadOnly gridCart As DataGridView = MakeGrid()
    Private ReadOnly cboPayment As New ComboBox()
    Private ReadOnly cboFarmer As New ComboBox()
    Private ReadOnly lblCredit As New Label()
    Private ReadOnly lblTotal As New Label()
    Private ReadOnly lblMsg As New Label()
    Private ReadOnly cart As New DataTable()
    Private WithEvents btnAdd As New Button()
    Private WithEvents btnRemove As New Button()
    Private WithEvents btnClear As New Button()
    Private WithEvents btnComplete As New Button()

    Public Sub New()
        Text = "Sales"
        StartPosition = FormStartPosition.CenterParent
        ClientSize = New Size(1100, 640)

        cart.Columns.Add("ProductID", GetType(Integer))
        cart.Columns.Add("Product", GetType(String))
        cart.Columns.Add("Qty", GetType(Integer))
        cart.Columns.Add("UnitPrice", GetType(Decimal))
        cart.Columns.Add("LineTotal", GetType(Decimal))

        ' Two columns: products on the left, cart and payment on the right
        Dim layout As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 1}
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 52.0F))
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 48.0F))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        Controls.Add(layout)

        Dim leftPanel As New Panel With {.Dock = DockStyle.Fill}
        Dim rightPanel As New Panel With {.Dock = DockStyle.Fill}
        layout.Controls.Add(leftPanel, 0, 0)
        layout.Controls.Add(rightPanel, 1, 0)

        ' ----- Left: product search -----
        leftPanel.Controls.Add(gridProducts)

        Dim searchPanel As New Panel With {.Dock = DockStyle.Top, .Height = 45}
        leftPanel.Controls.Add(searchPanel)
        AddLabel(searchPanel, "Search product:", 10, 14)
        txtSearch.SetBounds(120, 10, 300, 25)
        searchPanel.Controls.Add(txtSearch)

        Dim addPanel As New Panel With {.Dock = DockStyle.Bottom, .Height = 50}
        leftPanel.Controls.Add(addPanel)
        AddLabel(addPanel, "Quantity:", 10, 16)
        numQty.SetBounds(80, 12, 80, 25)
        numQty.Minimum = 1
        numQty.Maximum = 100000
        numQty.Value = 1
        btnAdd.Text = "Add to cart"
        btnAdd.SetBounds(180, 9, 140, 32)
        AddLabel(addPanel, "(or double-click a product)", 335, 16)
        addPanel.Controls.Add(numQty)
        addPanel.Controls.Add(btnAdd)

        ' ----- Right: cart and payment -----
        rightPanel.Controls.Add(gridCart)
        gridCart.DataSource = cart
        gridCart.Columns("ProductID").Visible = False
        gridCart.Columns("UnitPrice").DefaultCellStyle.Format = "N2"
        gridCart.Columns("LineTotal").DefaultCellStyle.Format = "N2"

        Dim payPanel As New Panel With {.Dock = DockStyle.Bottom, .Height = 205}
        rightPanel.Controls.Add(payPanel)

        lblTotal.Font = New Font("Segoe UI", 16.0F, FontStyle.Bold)
        lblTotal.AutoSize = True
        lblTotal.Left = 10
        lblTotal.Top = 8
        payPanel.Controls.Add(lblTotal)

        AddLabel(payPanel, "Payment:", 10, 58)
        cboPayment.SetBounds(80, 55, 130, 25)
        cboPayment.DropDownStyle = ComboBoxStyle.DropDownList
        cboPayment.Items.Add("Cash")
        cboPayment.Items.Add("MPesa")
        cboPayment.Items.Add("Credit")
        cboPayment.SelectedIndex = 0
        payPanel.Controls.Add(cboPayment)

        AddLabel(payPanel, "Farmer:", 235, 58)
        cboFarmer.SetBounds(290, 55, 235, 25)
        cboFarmer.DropDownStyle = ComboBoxStyle.DropDownList
        cboFarmer.Enabled = False
        payPanel.Controls.Add(cboFarmer)

        lblCredit.SetBounds(10, 88, 520, 22)
        lblCredit.ForeColor = Color.DimGray
        payPanel.Controls.Add(lblCredit)

        btnComplete.Text = "Complete sale"
        btnComplete.Font = New Font("Segoe UI", 10.0F, FontStyle.Bold)
        btnComplete.SetBounds(10, 118, 170, 42)
        btnRemove.Text = "Remove line"
        btnRemove.SetBounds(190, 118, 140, 42)
        btnClear.Text = "Clear cart"
        btnClear.SetBounds(340, 118, 110, 42)
        payPanel.Controls.Add(btnComplete)
        payPanel.Controls.Add(btnRemove)
        payPanel.Controls.Add(btnClear)

        lblMsg.SetBounds(10, 168, 520, 34)
        payPanel.Controls.Add(lblMsg)

        ' ----- Load data and wire events -----
        LoadProducts()
        LoadFarmers()
        UpdateTotal()

        AddHandler txtSearch.TextChanged, AddressOf OnSearchChanged
        AddHandler gridProducts.CellDoubleClick, AddressOf OnProductDoubleClick
        AddHandler cboPayment.SelectedIndexChanged, AddressOf OnPaymentChanged
        AddHandler cboFarmer.SelectedIndexChanged, AddressOf OnFarmerChanged
    End Sub

    ' ================= helpers =================

    Private Shared Function MakeGrid() As DataGridView
        Return New DataGridView With {
            .Dock = DockStyle.Fill,
            .ReadOnly = True,
            .AllowUserToAddRows = False,
            .AllowUserToDeleteRows = False,
            .MultiSelect = False,
            .RowHeadersVisible = False,
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            .BackgroundColor = SystemColors.Window}
    End Function

    Private Shared Sub AddLabel(parent As Control, caption As String, x As Integer, y As Integer)
        parent.Controls.Add(New Label With {.Text = caption, .Left = x, .Top = y, .AutoSize = True})
    End Sub

    Private Sub ShowMsg(text As String, isError As Boolean)
        lblMsg.ForeColor = If(isError, Color.Firebrick, Color.DarkGreen)
        lblMsg.Text = text
    End Sub

    Private Sub LoadProducts()
        gridProducts.DataSource = SaleService.SearchProducts(txtSearch.Text)
        If gridProducts.Columns.Contains("Price") Then
            gridProducts.Columns("Price").DefaultCellStyle.Format = "N2"
        End If
    End Sub

    Private Sub LoadFarmers()
        cboFarmer.DisplayMember = "Name"
        cboFarmer.ValueMember = "ID"
        cboFarmer.DataSource = FarmerService.GetFarmerList()
    End Sub

    Private Function SelectedFarmerId() As Integer
        Dim item = TryCast(cboFarmer.SelectedItem, DataRowView)
        If item Is Nothing Then Return 0
        Return Convert.ToInt32(item("ID"))
    End Function

    Private Sub UpdateTotal()
        Dim total As Decimal = 0D
        For Each r As DataRow In cart.Rows
            total += CDec(r("LineTotal"))
        Next
        lblTotal.Text = "TOTAL: KES " & total.ToString("N2")
    End Sub

    Private Sub ShowCreditInfo()
        Dim id = SelectedFarmerId()
        If Convert.ToString(cboPayment.SelectedItem) <> "Credit" OrElse id = 0 Then
            lblCredit.Text = ""
            Return
        End If
        Dim balance = FarmerService.GetBalance(id)
        Dim limit = FarmerService.GetLimit(id)
        lblCredit.Text = $"Balance KES {balance:N2}    Limit KES {limit:N2}    Available KES {Math.Max(0D, limit - balance):N2}"
    End Sub

    ' ================= events =================

    Private Sub OnSearchChanged(sender As Object, e As EventArgs)
        LoadProducts()
    End Sub

    Private Sub OnProductDoubleClick(sender As Object, e As DataGridViewCellEventArgs)
        If e.RowIndex >= 0 Then AddToCart()
    End Sub

    Private Sub OnPaymentChanged(sender As Object, e As EventArgs)
        cboFarmer.Enabled = (Convert.ToString(cboPayment.SelectedItem) = "Credit")
        ShowCreditInfo()
    End Sub

    Private Sub OnFarmerChanged(sender As Object, e As EventArgs)
        ShowCreditInfo()
    End Sub

    Private Sub btnAdd_Click(sender As Object, e As EventArgs) Handles btnAdd.Click
        AddToCart()
    End Sub

    Private Sub AddToCart()
        If gridProducts.CurrentRow Is Nothing Then
            ShowMsg("Select a product first.", True)
            Return
        End If

        Dim cells = gridProducts.CurrentRow.Cells
        Dim id = Convert.ToInt32(cells("ID").Value)
        Dim name = Convert.ToString(cells("Name").Value)
        Dim price = Convert.ToDecimal(cells("Price").Value)
        Dim inStock = Convert.ToInt32(cells("InStock").Value)
        Dim qty = CInt(numQty.Value)

        Dim existing As DataRow = Nothing
        For Each r As DataRow In cart.Rows
            If CInt(r("ProductID")) = id Then
                existing = r
                Exit For
            End If
        Next
        Dim already As Integer = If(existing Is Nothing, 0, CInt(existing("Qty")))

        If already + qty > inStock Then
            ShowMsg($"Only {inStock} of {name} in stock ({already} already in the cart).", True)
            Return
        End If

        If existing Is Nothing Then
            cart.Rows.Add(id, name, qty, price, price * qty)
        Else
            existing("Qty") = already + qty
            existing("LineTotal") = price * (already + qty)
        End If

        numQty.Value = 1
        ShowMsg("", False)
        UpdateTotal()
    End Sub

    Private Sub btnRemove_Click(sender As Object, e As EventArgs) Handles btnRemove.Click
        If gridCart.CurrentRow Is Nothing Then Return
        Dim drv = TryCast(gridCart.CurrentRow.DataBoundItem, DataRowView)
        If drv IsNot Nothing Then cart.Rows.Remove(drv.Row)
        UpdateTotal()
    End Sub

    Private Sub btnClear_Click(sender As Object, e As EventArgs) Handles btnClear.Click
        cart.Rows.Clear()
        UpdateTotal()
        ShowMsg("", False)
    End Sub

    Private Sub btnComplete_Click(sender As Object, e As EventArgs) Handles btnComplete.Click
        If cart.Rows.Count = 0 Then
            ShowMsg("The cart is empty.", True)
            Return
        End If

        Dim lines As New List(Of CartLine)
        For Each r As DataRow In cart.Rows
            lines.Add(New CartLine With {.ProductId = CInt(r("ProductID")), .Qty = CInt(r("Qty"))})
        Next

        Dim payment = Convert.ToString(cboPayment.SelectedItem)
        Dim farmerId = If(payment = "Credit", SelectedFarmerId(), 0)

        Dim result = SaleService.CompleteSale(lines, payment, farmerId)
        If Not result.Success Then
            ShowMsg(result.Message, True)
            LoadProducts()    ' stock may have changed
            Return
        End If

        cart.Rows.Clear()
        UpdateTotal()
        LoadProducts()
        ShowCreditInfo()
        ShowMsg("Sale #" & result.SaleId & " completed.", False)

        Using f As New ReceiptForm(SaleService.BuildReceipt(result.SaleId))
            f.ShowDialog(Me)
        End Using
    End Sub

End Class