Imports System.IO
Imports Microsoft.Data.Sqlite

Module Database

    ' Database lives in the user's AppData folder so it is never overwritten when you rebuild
    Private ReadOnly DbFolder As String = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UpriseAgrovet")
    Public ReadOnly DbPath As String = Path.Combine(DbFolder, "agrovet.db")

    Public Function GetConnection() As SqliteConnection
        Dim conn As New SqliteConnection($"Data Source={DbPath}")
        conn.Open()
        Using cmd = conn.CreateCommand()
            cmd.CommandText = "PRAGMA foreign_keys = ON;"
            cmd.ExecuteNonQuery()
        End Using
        Return conn
    End Function

    ' Helper to create a SQL parameter (handles Nothing as NULL)
    Public Function Param(name As String, value As Object) As SqliteParameter
        Return New SqliteParameter(name, If(value, DBNull.Value))
    End Function

    Private Sub AddParams(cmd As SqliteCommand, params() As SqliteParameter)
        For Each prm In params
            cmd.Parameters.Add(prm)
        Next
    End Sub

    Public Function ExecuteNonQuery(sql As String, ParamArray params() As SqliteParameter) As Integer
        Using conn = GetConnection()
            Using cmd = conn.CreateCommand()
                cmd.CommandText = sql
                AddParams(cmd, params)
                Return cmd.ExecuteNonQuery()
            End Using
        End Using
    End Function

    Public Function ExecuteScalar(sql As String, ParamArray params() As SqliteParameter) As Object
        Using conn = GetConnection()
            Using cmd = conn.CreateCommand()
                cmd.CommandText = sql
                AddParams(cmd, params)
                Return cmd.ExecuteScalar()
            End Using
        End Using
    End Function

    Public Function GetTable(sql As String, ParamArray params() As SqliteParameter) As DataTable
        Using conn = GetConnection()
            Using cmd = conn.CreateCommand()
                cmd.CommandText = sql
                AddParams(cmd, params)
                Using reader = cmd.ExecuteReader()
                    Dim dt As New DataTable()
                    For i = 0 To reader.FieldCount - 1
                        dt.Columns.Add(reader.GetName(i), GetType(Object))
                    Next

                    Dim values(reader.FieldCount - 1) As Object
                    While reader.Read()
                        reader.GetValues(values)
                        dt.Rows.Add(values)
                    End While

                    Return dt
                End Using
            End Using
        End Using
    End Function

    ' Called once at startup: creates the folder, tables and the first admin
    Public Sub Initialize()
        Directory.CreateDirectory(DbFolder)
        ExecuteNonQuery(SchemaSql)
        CreateDefaultAdmin()
    End Sub

    Private Sub CreateDefaultAdmin()
        Dim count = Convert.ToInt32(ExecuteScalar("SELECT COUNT(*) FROM users"))
        If count > 0 Then Return

        UserService.EnsureLogin("admin", "admin@123", "Admin")
        UserService.EnsureLogin("cashier", "cashier@123", "Cashier")
    End Sub

    Private ReadOnly SchemaSql As String = "
CREATE TABLE IF NOT EXISTS users (
  user_id INTEGER PRIMARY KEY,
  username TEXT UNIQUE NOT NULL,
  password_hash TEXT NOT NULL,
  salt TEXT NOT NULL,
  role TEXT NOT NULL CHECK(role IN ('Admin','Cashier')),
  is_active INTEGER NOT NULL DEFAULT 1,
  failed_attempts INTEGER NOT NULL DEFAULT 0,
  locked_until TEXT
);

CREATE TABLE IF NOT EXISTS products (
  product_id INTEGER PRIMARY KEY,
  name TEXT NOT NULL,
  category TEXT,
  unit TEXT,
  buying_price REAL NOT NULL,
  selling_price REAL NOT NULL,
  reorder_level INTEGER NOT NULL DEFAULT 10,
  usage_instructions TEXT
);

CREATE TABLE IF NOT EXISTS batches (
  batch_id INTEGER PRIMARY KEY,
  product_id INTEGER NOT NULL REFERENCES products(product_id),
  batch_no TEXT,
  expiry_date TEXT NOT NULL,
  qty_received INTEGER NOT NULL,
  qty_remaining INTEGER NOT NULL,
  received_on TEXT NOT NULL DEFAULT (date('now'))
);

CREATE TABLE IF NOT EXISTS farmers (
  farmer_id INTEGER PRIMARY KEY,
  name TEXT NOT NULL,
  phone TEXT UNIQUE NOT NULL,
  village TEXT,
  credit_limit REAL NOT NULL DEFAULT 0,
  portal_token TEXT UNIQUE
);

CREATE TABLE IF NOT EXISTS sales (
  sale_id INTEGER PRIMARY KEY,
  sale_date TEXT NOT NULL DEFAULT (datetime('now','localtime')),
  user_id INTEGER NOT NULL REFERENCES users(user_id),
  farmer_id INTEGER REFERENCES farmers(farmer_id),
  payment_type TEXT NOT NULL CHECK(payment_type IN ('Cash','Credit','MPesa')),
  total REAL NOT NULL
);

CREATE TABLE IF NOT EXISTS sale_items (
  item_id INTEGER PRIMARY KEY,
  sale_id INTEGER NOT NULL REFERENCES sales(sale_id),
  batch_id INTEGER NOT NULL REFERENCES batches(batch_id),
  qty INTEGER NOT NULL,
  unit_price REAL NOT NULL,
  unit_cost REAL NOT NULL
);

CREATE TABLE IF NOT EXISTS credit_ledger (
  entry_id INTEGER PRIMARY KEY,
  farmer_id INTEGER NOT NULL REFERENCES farmers(farmer_id),
  sale_id INTEGER REFERENCES sales(sale_id),
  entry_type TEXT NOT NULL CHECK(entry_type IN ('Charge','Payment')),
  amount REAL NOT NULL,
  entry_date TEXT NOT NULL DEFAULT (datetime('now','localtime')),
  user_id INTEGER NOT NULL REFERENCES users(user_id)
);

CREATE TABLE IF NOT EXISTS audit_log (
  log_id INTEGER PRIMARY KEY,
  user_id INTEGER,
  action TEXT NOT NULL,
  details TEXT,
  logged_at TEXT NOT NULL DEFAULT (datetime('now','localtime'))
);
"

End Module