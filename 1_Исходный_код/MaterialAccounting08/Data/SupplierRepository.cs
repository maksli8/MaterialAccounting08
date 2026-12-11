
using Microsoft.Data.SqlClient;
using MaterialAccounting08.Models;

namespace MaterialAccounting08.Data;

public class SupplierRepository
{
    public async Task<List<Supplier>> GetAllAsync()
    {
        var list = new List<Supplier>();

        const string sql = """
            SELECT ID, Title, INN, StartDate, QualityRating, SupplierType
            FROM dbo.Supplier
            ORDER BY Title;
            """;

        await using var cn = Database.GetConnection();
        await cn.OpenAsync();

        await using var cmd = new SqlCommand(sql, cn);
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
        {
            list.Add(new Supplier
            {
                ID = rd.GetInt32(0),
                Title = rd.GetString(1),
                INN = rd.IsDBNull(2) ? "" : rd.GetString(2),
                StartDate = rd.IsDBNull(3) ? null : rd.GetDateTime(3),
                QualityRating = rd.IsDBNull(4) ? null : rd.GetInt32(4),
                SupplierType = rd.IsDBNull(5) ? "" : rd.GetString(5)
            });
        }

        return list;
    }

    public async Task SaveAsync(Supplier s)
    {
        if (string.IsNullOrWhiteSpace(s.Title))
            throw new InvalidOperationException("Введите наименование поставщика.");

        await using var cn = Database.GetConnection();
        await cn.OpenAsync();

        if (s.ID == 0)
        {
            const string sql = """
                INSERT INTO dbo.Supplier
                    (Title, INN, StartDate, QualityRating, SupplierType)
                VALUES
                    (@Title, @INN, GETDATE(), @Rating, @Type);
                """;

            await using var cmd = new SqlCommand(sql, cn);

            cmd.Parameters.AddWithValue("@Title", s.Title.Trim());
            cmd.Parameters.AddWithValue("@INN",
                string.IsNullOrWhiteSpace(s.INN) ? DBNull.Value : s.INN.Trim());
            cmd.Parameters.AddWithValue("@Rating",
                (object?)s.QualityRating ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Type",
                string.IsNullOrWhiteSpace(s.SupplierType)
                    ? DBNull.Value
                    : s.SupplierType);

            await cmd.ExecuteNonQueryAsync();
        }
        else
        {
            const string sql = """
                UPDATE dbo.Supplier
                SET Title = @Title,
                    INN = @INN,
                    QualityRating = @Rating,
                    SupplierType = @Type
                WHERE ID = @Id;
                """;

            await using var cmd = new SqlCommand(sql, cn);

            cmd.Parameters.AddWithValue("@Id", s.ID);
            cmd.Parameters.AddWithValue("@Title", s.Title.Trim());
            cmd.Parameters.AddWithValue("@INN",
                string.IsNullOrWhiteSpace(s.INN) ? DBNull.Value : s.INN.Trim());
            cmd.Parameters.AddWithValue("@Rating",
                (object?)s.QualityRating ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Type",
                string.IsNullOrWhiteSpace(s.SupplierType)
                    ? DBNull.Value
                    : s.SupplierType);

            await cmd.ExecuteNonQueryAsync();
        }
    }

    public async Task DeleteAsync(int id)
    {
        await using var cn = Database.GetConnection();
        await cn.OpenAsync();

        await using var cmd = new SqlCommand(
            """
            DELETE FROM dbo.MaterialSupplier WHERE SupplierID = @Id;
            DELETE FROM dbo.Supplier WHERE ID = @Id;
            """, cn);

        cmd.Parameters.AddWithValue("@Id", id);

        await cmd.ExecuteNonQueryAsync();
    }
}
