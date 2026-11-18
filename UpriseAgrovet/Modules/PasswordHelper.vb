Imports System.Security.Cryptography

Module PasswordHelper

    Public Function NewSalt() As String
        Return Convert.ToBase64String(RandomNumberGenerator.GetBytes(16))
    End Function

    Public Function HashPassword(password As String, saltBase64 As String) As String
        Dim salt = Convert.FromBase64String(saltBase64)
        Dim hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100000, HashAlgorithmName.SHA256, 32)
        Return Convert.ToBase64String(hash)
    End Function

    Public Function VerifyPassword(password As String, saltBase64 As String, expectedHash As String) As Boolean
        Dim actual = Convert.FromBase64String(HashPassword(password, saltBase64))
        Dim expected = Convert.FromBase64String(expectedHash)
        Return CryptographicOperations.FixedTimeEquals(actual, expected)
    End Function

End Module