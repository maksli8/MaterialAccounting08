using Microsoft.Data.SqlClient;

namespace MaterialAccounting08.Data;

public static class Database
{
    private const string ConnectionString =
        @"Server=DESKTOP-UPD09DG\OBUV;Database=MaterialAccounting08;Integrated Security=True;TrustServerCertificate=True;";

    public static SqlConnection GetConnection() => new(ConnectionString);
}