using Microsoft.Data.SqlClient;
using MaterialAccounting08.Models;

namespace MaterialAccounting08.Data;

public class MaterialRepository
{
    public async Task<List<Material>> GetMaterialsAsync()
    {
        const string sql = """
            SELECT m.ID, m.Title, m.MaterialTypeID, mt.Title AS MaterialType,
                   m.CountInStock, m.MinCount, m.CountInPack, m.Unit,
                   m.Cost, m.Image, m.Description,
                   ISNULL(sup.SupplierNames, N'') AS Suppliers
            FROM dbo.Material m
            INNER JOIN dbo.MaterialType mt ON mt.ID = m.MaterialTypeID
            OUTER APPLY
            (
                SELECT STUFF
                (
                    (
                        SELECT N', ' + s.Title
                        FROM dbo.MaterialSupplier ms
                        INNER JOIN dbo.Supplier s ON s.ID = ms.SupplierID
                        WHERE ms.MaterialID = m.ID
                        ORDER BY s.Title
                        FOR XML PATH(''), TYPE
                    ).value('.', 'nvarchar(max)'),
                    1, 2, N''
                ) AS SupplierNames
            ) sup
            ORDER BY m.ID;
            """;

        var result = new List<Material>();

        await using var cn = Database.GetConnection();
        await cn.OpenAsync();

        await using var cmd = new SqlCommand(sql, cn);
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
        {
            result.Add(new Material
            {
                ID = rd.GetInt32(0),
                Title = rd.GetString(1),
                MaterialTypeID = rd.GetInt32(2),
                MaterialType = rd.GetString(3),
                CountInStock = rd.IsDBNull(4) ? 0 : Convert.ToDouble(rd.GetValue(4)),
                MinCount = rd.IsDBNull(5) ? 0 : Convert.ToDouble(rd.GetValue(5)),
                CountInPack = rd.IsDBNull(6) ? 0 : Convert.ToInt32(rd.GetValue(6)),
                Unit = rd.IsDBNull(7) ? "" : rd.GetString(7),
                Cost = rd.IsDBNull(8) ? 0 : Convert.ToDecimal(rd.GetValue(8)),
                Image = rd.IsDBNull(9) ? null : rd.GetString(9),
                Description = rd.IsDBNull(10) ? null : rd.GetString(10),
                Suppliers = rd.IsDBNull(11) ? "" : rd.GetString(11)
            });
        }

        return result;
    }

    public async Task<List<(int Id, string Title)>> GetMaterialTypesAsync()
    {
        var result = new List<(int, string)>();

        await using var cn = Database.GetConnection();
        await cn.OpenAsync();

        await using var cmd = new SqlCommand(
            "SELECT ID, Title FROM dbo.MaterialType ORDER BY Title;", cn);

        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
            result.Add((rd.GetInt32(0), rd.GetString(1)));

        return result;
    }

    public async Task SaveMaterialAsync(Material m)
    {
        if (string.IsNullOrWhiteSpace(m.Title))
            throw new InvalidOperationException("Введите название материала.");

        if (m.CountInPack < 0 || m.CountInStock < 0 || m.MinCount < 0 || m.Cost < 0)
            throw new InvalidOperationException("Количество, минимум и цена не могут быть отрицательными.");

        await using var cn = Database.GetConnection();
        await cn.OpenAsync();

        if (m.ID == 0)
        {
            await using var tx = (SqlTransaction)await cn.BeginTransactionAsync();

            try
            {
                const string sql = """
                    INSERT INTO dbo.Material
                        (Title, CountInPack, Unit, CountInStock, MinCount, Description, Cost, Image, MaterialTypeID)
                    VALUES
                        (@Title, @Pack, @Unit, @Stock, @Min, @Description, @Cost, @Image, @TypeId);
                    SELECT CAST(SCOPE_IDENTITY() AS int);
                    """;

                await using var cmd = new SqlCommand(sql, cn, tx);
                AddMaterialParameters(cmd, m);
                m.ID = Convert.ToInt32(await cmd.ExecuteScalarAsync());

                await using var hist = new SqlCommand(
                    """
                    INSERT INTO dbo.MaterialCountHistory
                        (MaterialID, ChangeDate, CountValue)
                    VALUES (@Id, GETDATE(), @Stock);
                    """, cn, tx);

                hist.Parameters.AddWithValue("@Id", m.ID);
                hist.Parameters.AddWithValue("@Stock", m.CountInStock);
                await hist.ExecuteNonQueryAsync();

                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }
        else
        {
            const string sql = """
                UPDATE dbo.Material
                SET Title=@Title, CountInPack=@Pack, Unit=@Unit,
                    MinCount=@Min, Description=@Description, Cost=@Cost, Image=@Image,
                    MaterialTypeID=@TypeId
                WHERE ID=@Id;
                """;

            await using var cmd = new SqlCommand(sql, cn);
            AddMaterialParameters(cmd, m);
            cmd.Parameters.AddWithValue("@Id", m.ID);
            await cmd.ExecuteNonQueryAsync();
        }
    }

    private static void AddMaterialParameters(SqlCommand cmd, Material m)
    {
        cmd.Parameters.AddWithValue("@Title", m.Title.Trim());
        cmd.Parameters.AddWithValue("@Pack", m.CountInPack);
        cmd.Parameters.AddWithValue("@Unit", m.Unit ?? "");
        cmd.Parameters.AddWithValue("@Stock", m.CountInStock);
        cmd.Parameters.AddWithValue("@Min", m.MinCount);
        cmd.Parameters.AddWithValue("@Description", (object?)m.Description ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Cost", m.Cost);
        cmd.Parameters.AddWithValue("@Image", (object?)m.Image ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@TypeId", m.MaterialTypeID);
    }

    public async Task DeleteMaterialAsync(int id)
    {
        await using var cn = Database.GetConnection();
        await cn.OpenAsync();
        await using var tx = (SqlTransaction)await cn.BeginTransactionAsync();

        try
        {
            // До удаления проверяем, не используется ли материал в составе продукции.
            await using var check = new SqlCommand(
                "SELECT COUNT(*) FROM dbo.ProductMaterial WHERE MaterialID=@Id;", cn, tx);
            check.Parameters.AddWithValue("@Id", id);

            int usageCount = Convert.ToInt32(await check.ExecuteScalarAsync());

            if (usageCount > 0)
                throw new InvalidOperationException(
                    "Нельзя удалить материал: он используется в составе продукции.");

            await using var cmd = new SqlCommand(
                """
                DELETE FROM dbo.MaterialCountHistory WHERE MaterialID=@Id;
                DELETE FROM dbo.MaterialSupplier WHERE MaterialID=@Id;
                DELETE FROM dbo.Material WHERE ID=@Id;
                """, cn, tx);

            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task ChangeStockAsync(int materialId, double amount, bool receipt)
    {
        if (amount <= 0)
            throw new InvalidOperationException("Количество должно быть больше нуля.");

        await using var cn = Database.GetConnection();
        await cn.OpenAsync();
        await using var tx = (SqlTransaction)await cn.BeginTransactionAsync();

        try
        {
            await using var get = new SqlCommand(
                "SELECT CountInStock FROM dbo.Material WITH (UPDLOCK, ROWLOCK) WHERE ID=@Id;", cn, tx);
            get.Parameters.AddWithValue("@Id", materialId);

            var value = await get.ExecuteScalarAsync();

            if (value is null || value == DBNull.Value)
                throw new InvalidOperationException("Материал не найден.");

            double oldStock = Convert.ToDouble(value);
            double newStock = receipt ? oldStock + amount : oldStock - amount;

            if (newStock < 0)
                throw new InvalidOperationException("Недостаточно материала на складе.");

            await using var upd = new SqlCommand(
                "UPDATE dbo.Material SET CountInStock=@Stock WHERE ID=@Id;", cn, tx);
            upd.Parameters.AddWithValue("@Stock", newStock);
            upd.Parameters.AddWithValue("@Id", materialId);
            await upd.ExecuteNonQueryAsync();

            await using var hist = new SqlCommand(
                """
                INSERT INTO dbo.MaterialCountHistory
                    (MaterialID, ChangeDate, CountValue)
                VALUES (@Id, GETDATE(), @Stock);
                """, cn, tx);
            hist.Parameters.AddWithValue("@Id", materialId);
            hist.Parameters.AddWithValue("@Stock", newStock);
            await hist.ExecuteNonQueryAsync();

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task SetStockAsync(int materialId, double targetStock)
    {
        if (targetStock < 0)
            throw new InvalidOperationException("Остаток не может быть отрицательным.");

        await using var cn = Database.GetConnection();
        await cn.OpenAsync();
        await using var tx = (SqlTransaction)await cn.BeginTransactionAsync();

        try
        {
            await using var upd = new SqlCommand(
                "UPDATE dbo.Material SET CountInStock=@Stock WHERE ID=@Id;", cn, tx);
            upd.Parameters.AddWithValue("@Stock", targetStock);
            upd.Parameters.AddWithValue("@Id", materialId);

            if (await upd.ExecuteNonQueryAsync() == 0)
                throw new InvalidOperationException("Материал не найден.");

            await using var hist = new SqlCommand(
                """
                INSERT INTO dbo.MaterialCountHistory
                    (MaterialID, ChangeDate, CountValue)
                VALUES (@Id, GETDATE(), @Stock);
                """, cn, tx);
            hist.Parameters.AddWithValue("@Id", materialId);
            hist.Parameters.AddWithValue("@Stock", targetStock);
            await hist.ExecuteNonQueryAsync();

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<List<StockHistory>> GetHistoryAsync()
    {
        const string sql = """
            SELECT h.ID, h.MaterialID, m.Title, h.ChangeDate, h.CountValue
            FROM dbo.MaterialCountHistory h
            INNER JOIN dbo.Material m ON m.ID = h.MaterialID
            ORDER BY h.ChangeDate DESC, h.ID DESC;
            """;

        var result = new List<StockHistory>();

        await using var cn = Database.GetConnection();
        await cn.OpenAsync();

        await using var cmd = new SqlCommand(sql, cn);
        await using var rd = await cmd.ExecuteReaderAsync();

        while (await rd.ReadAsync())
        {
            result.Add(new StockHistory
            {
                ID = rd.GetInt32(0),
                MaterialID = rd.GetInt32(1),
                MaterialTitle = rd.GetString(2),
                ChangeDate = rd.GetDateTime(3),
                CountValue = Convert.ToDouble(rd.GetValue(4))
            });
        }

        return result;
    }
}
