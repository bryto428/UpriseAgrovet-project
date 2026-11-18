Module AppSession
    Public CurrentUserId As Integer
    Public CurrentUsername As String = ""
    Public CurrentRole As String = ""

    Public ReadOnly Property IsAdmin As Boolean
        Get
            Return CurrentRole = "Admin"
        End Get
    End Property
End Module