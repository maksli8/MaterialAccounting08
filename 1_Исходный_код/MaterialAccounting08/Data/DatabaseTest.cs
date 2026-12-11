
using Microsoft.Data.SqlClient;

namespace MaterialAccounting08.Data
{
    public static class DatabaseTest
    {
        public static async Task<string> CheckConnectionAsync()
        {
            try
            {
                using SqlConnection connection = Database.GetConnection();
                await connection.OpenAsync();

                using SqlCommand command = new SqlCommand(
                    "SELECT COUNT(*) FROM Material", connection);

                object? result = await command.ExecuteScalarAsync();
                int count = Convert.ToInt32(result);

                return $"Подключение успешно! Материалов в базе: {count}";
            }
            catch (Exception ex)
            {
                return $"Ошибка подключения: {ex.Message}";
            }
        }
    }
}
