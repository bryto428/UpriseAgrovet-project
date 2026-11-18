Public Class ReceiptForm
    Inherits Form

    Private ReadOnly receiptText As String
    Private ReadOnly txt As New TextBox()
    Private WithEvents btnPrint As New Button()
    Private WithEvents btnClose As New Button()
    Private WithEvents doc As New System.Drawing.Printing.PrintDocument()

    Public Sub New(receipt As String)
        receiptText = receipt
        Me.Text = "Receipt"
        StartPosition = FormStartPosition.CenterParent
        ClientSize = New Size(440, 560)

        txt.Dock = DockStyle.Fill
        txt.Multiline = True
        txt.ReadOnly = True
        txt.ScrollBars = ScrollBars.Vertical
        txt.Font = New Font("Consolas", 10.0F)
        txt.Text = receipt
        txt.BackColor = Color.White
        Controls.Add(txt)

        Dim bottom As New Panel With {.Dock = DockStyle.Bottom, .Height = 50}
        Controls.Add(bottom)

        btnPrint.Text = "Print"
        btnPrint.SetBounds(10, 10, 120, 32)
        btnClose.Text = "Close"
        btnClose.SetBounds(140, 10, 120, 32)
        bottom.Controls.Add(btnPrint)
        bottom.Controls.Add(btnClose)
    End Sub

    Private Sub btnPrint_Click(sender As Object, e As EventArgs) Handles btnPrint.Click
        Using dlg As New PrintDialog()
            dlg.Document = doc
            dlg.UseEXDialog = True
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                doc.Print()
            End If
        End Using
    End Sub

    Private Sub doc_PrintPage(sender As Object, e As System.Drawing.Printing.PrintPageEventArgs) Handles doc.PrintPage
        Using f As New Font("Consolas", 9.0F)
            e.Graphics.DrawString(receiptText, f, Brushes.Black, e.MarginBounds.Left, e.MarginBounds.Top)
        End Using
        e.HasMorePages = False
    End Sub

    Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
        Me.Close()
    End Sub

End Class