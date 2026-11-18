Public Class ProductsForm
    Inherits Form

    Private ReadOnly tabs As New TabControl() With {.Dock = DockStyle.Fill}

    ' --- Products tab ---
    Private ReadOnly gridProducts As DataGridView = MakeGrid()
    Private ReadOnly txtName As New TextBox()
    Private ReadOnly cboCategory As New ComboBox()
    Private ReadOnly txtUnit As New TextBox()
    Private ReadOnly numBuy As New NumericUpDown()
    Private ReadOnly numSell As New NumericUpDown()
    Private ReadOnly numReorder As New NumericUpDown()
    Private ReadOnly txtUsage As New TextBox()
    Private ReadOnly lblProdMsg As New Label()
    Private WithEvents btnSaveNew As New Button()
    Private WithEvents btnUpdate As New Button()
    Private WithEvents btnClear As New Button()
    Private selectedProductId As Integer = 0

    ' --- Receive stock tab (Admin only) ---
    Private ReadOnly cboProduct As New ComboBox()
    Private ReadOnly txtBatchNo As New TextBox()
    Private ReadOnly dtpExpiry As New DateTimePicker()
    Private ReadOnly numQty As New NumericUpDown()
    Private ReadOnly gridBatches As DataGridView = MakeGrid()
    Private ReadOnly lblRecvMsg As New Label()
    Private WithEvents btnReceive As New Button()

    ' --- Alerts tab ---
    Private ReadOnly gridExpired As DataGridView = MakeGrid()
    Private ReadOnly gridNear As DataGridView = MakeGrid()
    Private ReadOnly gridLow As DataGridView = MakeGrid()
    Private ReadOnly lblAlertMsg As New Label()
    Private WithEvents btnWriteOff As New Button()

    Public Sub New()
        Text = "Products and Stock"
        StartPosition = FormStartPosition.CenterParent
        ClientSize = New Size(1000, 620)
        Controls.Add(tabs)

        BuildProductsTab()
        If AppSession.IsAdmin Then BuildReceiveTab()
        BuildAlertsTab()

        RefreshAll()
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

    Private Shared Sub ShowMsg(lbl As Label, problem As String, successText As String)
        If problem = "" Then
            lbl.ForeColor = Color.DarkGreen
            lbl.Text = successText
        Else
            lbl.ForeColor = Color.Firebrick
            lbl.Text = problem
        End If
    End Sub

    ' ================= Products tab =================

    Private Sub BuildProductsTab()
        Dim page As New TabPage("Products")
        tabs.TabPages.Add(page)
        page.Controls.Add(gridProducts)   ' fill control first

        If Not AppSession.IsAdmin Then Return   ' cashiers: read-only list

        Dim panel As New Panel With {.Dock = DockStyle.Top, .Height = 185}
        page.Controls.Add(panel)

        AddLabel(panel, "Name", 15, 18)
        txtName.SetBounds(110, 15, 220, 25)

        AddLabel(panel, "Category", 350, 18)
        cboCategory.SetBounds(420, 15, 170, 25)
        For Each c In {"Fertilizer", "Pesticide", "Herbicide", "Seeds", "Animal feed",
                       "Veterinary drug", "Farm equipment", "Other"}
            cboCategory.Items.Add(c)
        Next

        AddLabel(panel, "Unit (kg, litre, packet)", 610, 18)
        txtUnit.SetBounds(770, 15, 110, 25)

        AddLabel(panel, "Buying price", 15, 53)
        numBuy.SetBounds(110, 50, 110, 25)
        numBuy.DecimalPlaces = 2
        numBuy.Maximum = 1000000

        AddLabel(panel, "Selling price", 250, 53)
        numSell.SetBounds(335, 50, 110, 25)
        numSell.DecimalPlaces = 2
        numSell.Maximum = 1000000

        AddLabel(panel, "Reorder level", 480, 53)
        numReorder.SetBounds(570, 50, 80, 25)
        numReorder.Maximum = 100000
        numReorder.Value = 10

        AddLabel(panel, "Usage / dosage", 15, 90)
        txtUsage.SetBounds(110, 87, 770, 50)
        txtUsage.Multiline = True

        btnSaveNew.Text = "Save as new product"
        btnSaveNew.SetBounds(15, 145, 170, 30)
        btnUpdate.Text = "Update selected"
        btnUpdate.SetBounds(195, 145, 150, 30)
        btnClear.Text = "Clear"
        btnClear.SetBounds(355, 145, 90, 30)
        lblProdMsg.SetBounds(465, 150, 500, 25)

        panel.Controls.Add(txtName)
        panel.Controls.Add(cboCategory)
        panel.Controls.Add(txtUnit)
        panel.Controls.Add(numBuy)
        panel.Controls.Add(numSell)
        panel.Controls.Add(numReorder)
        panel.Controls.Add(txtUsage)
        panel.Controls.Add(btnSaveNew)
        panel.Controls.Add(btnUpdate)
        panel.Controls.Add(btnClear)
        panel.Controls.Add(lblProdMsg)

        AddHandler gridProducts.SelectionChanged, AddressOf OnProductSelected
    End Sub

    Private Sub OnProductSelected(sender As Object, e As EventArgs)
        If gridProducts.CurrentRow Is Nothing Then Return
        Dim c = gridProducts.CurrentRow.Cells
        selectedProductId = Convert.ToInt32(c("ID").Value)
        txtName.Text = Convert.ToString(c("Name").Value)
        cboCategory.Text = Convert.ToString(c("Category").Value)
        txtUnit.Text = Convert.ToString(c("Unit").Value)
        numBuy.Value = Convert.ToDecimal(c("BuyPrice").Value)
        numSell.Value = Convert.ToDecimal(c("SellPrice").Value)
        numReorder.Value = Convert.ToDecimal(c("Reorder").Value)
        txtUsage.Text = Convert.ToString(c("Usage").Value)
    End Sub

    Private Sub ClearProductFields()
        selectedProductId = 0
        txtName.Clear()
        cboCategory.Text = ""
        txtUnit.Clear()
        numBuy.Value = 0
        numSell.Value = 0
        numReorder.Value = 10
        txtUsage.Clear()
    End Sub

    Private Sub btnSaveNew_Click(sender As Object, e As EventArgs) Handles btnSaveNew.Click
        Dim problem = StockService.AddProduct(txtName.Text, cboCategory.Text, txtUnit.Text,
                                              numBuy.Value, numSell.Value, CInt(numReorder.Value), txtUsage.Text)
        ShowMsg(lblProdMsg, problem, "Product added.")
        If problem = "" Then
            ClearProductFields()
            RefreshAll()
        End If
    End Sub

    Private Sub btnUpdate_Click(sender As Object, e As EventArgs) Handles btnUpdate.Click
        Dim problem = StockService.UpdateProduct(selectedProductId, txtName.Text, cboCategory.Text, txtUnit.Text,
                                                 numBuy.Value, numSell.Value, CInt(numReorder.Value), txtUsage.Text)
        ShowMsg(lblProdMsg, problem, "Product updated.")
        If problem = "" Then RefreshAll()
    End Sub

    Private Sub btnClear_Click(sender As Object, e As EventArgs) Handles btnClear.Click
        ClearProductFields()
        lblProdMsg.Text = ""
    End Sub

    ' ================= Receive stock tab =================

    Private Sub BuildReceiveTab()
        Dim page As New TabPage("Receive Stock")
        tabs.TabPages.Add(page)
        page.Controls.Add(gridBatches)

        Dim panel As New Panel With {.Dock = DockStyle.Top, .Height = 135}
        page.Controls.Add(panel)

        AddLabel(panel, "Product", 15, 18)
        cboProduct.SetBounds(100, 15, 300, 25)
        cboProduct.DropDownStyle = ComboBoxStyle.DropDownList

        AddLabel(panel, "Batch no.", 430, 18)
        txtBatchNo.SetBounds(510, 15, 150, 25)

        AddLabel(panel, "Expiry date", 15, 58)
        dtpExpiry.SetBounds(100, 55, 160, 25)
        dtpExpiry.Format = DateTimePickerFormat.Short
        dtpExpiry.MinDate = DateTime.Today.AddDays(1)

        AddLabel(panel, "Quantity", 290, 58)
        numQty.SetBounds(360, 55, 100, 25)
        numQty.Minimum = 1
        numQty.Maximum = 1000000
        numQty.Value = 1

        btnReceive.Text = "Receive stock"
        btnReceive.SetBounds(510, 52, 150, 30)
        lblRecvMsg.SetBounds(15, 98, 640, 25)

        panel.Controls.Add(cboProduct)
        panel.Controls.Add(txtBatchNo)
        panel.Controls.Add(dtpExpiry)
        panel.Controls.Add(numQty)
        panel.Controls.Add(btnReceive)
        panel.Controls.Add(lblRecvMsg)
    End Sub

    Private Sub btnReceive_Click(sender As Object, e As EventArgs) Handles btnReceive.Click
        If cboProduct.SelectedValue Is Nothing Then
            ShowMsg(lblRecvMsg, "Add a product first (Products tab).", "")
            Return
        End If

        Dim problem = StockService.ReceiveBatch(Convert.ToInt32(cboProduct.SelectedValue),
                                                txtBatchNo.Text.Trim(), dtpExpiry.Value.Date, CInt(numQty.Value))
        ShowMsg(lblRecvMsg, problem, "Stock received.")
        If problem = "" Then
            txtBatchNo.Clear()
            numQty.Value = 1
            RefreshStockViews()
        End If
    End Sub

    ' ================= Alerts tab =================

    Private Sub BuildAlertsTab()
        Dim page As New TabPage("Alerts")
        tabs.TabPages.Add(page)

        Dim layout As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 3}
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        For i = 1 To 3
            layout.RowStyles.Add(New RowStyle(SizeType.Percent, 33.33F))
        Next
        page.Controls.Add(layout)   ' fill control first

        AddGroup(layout, 0, "EXPIRED: do not sell, dispose of these", gridExpired)
        AddGroup(layout, 1, "Expiring within 30 days", gridNear)
        AddGroup(layout, 2, "Low stock (at or below reorder level)", gridLow)

        If AppSession.IsAdmin Then
            Dim bottom As New Panel With {.Dock = DockStyle.Bottom, .Height = 45}
            page.Controls.Add(bottom)
            btnWriteOff.Text = "Write off selected expired batch"
            btnWriteOff.SetBounds(10, 8, 230, 30)
            lblAlertMsg.SetBounds(255, 13, 600, 25)
            bottom.Controls.Add(btnWriteOff)
            bottom.Controls.Add(lblAlertMsg)
        End If
    End Sub

    Private Shared Sub AddGroup(layout As TableLayoutPanel, row As Integer, title As String, grid As DataGridView)
        Dim box As New GroupBox With {.Text = title, .Dock = DockStyle.Fill}
        box.Controls.Add(grid)
        layout.Controls.Add(box, 0, row)
    End Sub

    Private Sub btnWriteOff_Click(sender As Object, e As EventArgs) Handles btnWriteOff.Click
        If gridExpired.CurrentRow Is Nothing Then
            ShowMsg(lblAlertMsg, "Select an expired batch in the top list first.", "")
            Return
        End If

        Dim batchId = Convert.ToInt32(gridExpired.CurrentRow.Cells("BatchID").Value)
        Dim productName = Convert.ToString(gridExpired.CurrentRow.Cells("Product").Value)

        Dim answer = MessageBox.Show(
            "Write off all remaining stock of " & productName & "? This cannot be undone.",
            "Confirm write-off", MessageBoxButtons.YesNo, MessageBoxIcon.Warning)
        If answer <> DialogResult.Yes Then Return

        Dim problem = StockService.WriteOffBatch(batchId)
        ShowMsg(lblAlertMsg, problem, "Batch written off.")
        If problem = "" Then RefreshStockViews()
    End Sub

    ' ================= refreshing =================

    ' Grids that change when stock moves
    Private Sub RefreshStockViews()
        gridProducts.DataSource = StockService.GetProducts(AppSession.IsAdmin)
        If gridProducts.Columns.Contains("Usage") Then gridProducts.Columns("Usage").Visible = False
        gridExpired.DataSource = StockService.GetExpiredBatches()
        gridNear.DataSource = StockService.GetNearExpiry()
        gridLow.DataSource = StockService.GetLowStock()
        If AppSession.IsAdmin Then gridBatches.DataSource = StockService.GetRecentBatches()
    End Sub

    ' Everything, including the product drop-down
    Private Sub RefreshAll()
        RefreshStockViews()
        If AppSession.IsAdmin Then
            cboProduct.DisplayMember = "Name"
            cboProduct.ValueMember = "ID"
            cboProduct.DataSource = StockService.GetProductList()
        End If
    End Sub

End Class