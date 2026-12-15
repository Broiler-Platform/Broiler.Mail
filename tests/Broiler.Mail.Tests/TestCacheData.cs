using Broiler.Data.AdoNet;

namespace Broiler.Mail.Tests;

internal static class TestCacheData
{
    internal static void Execute(string path, string sql, byte[]? payload = null)
    {
        var settings = new BroilerConnectionStringBuilder { DataSource = path };
        using var connection = new BroilerConnection(settings.ConnectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        if (payload is not null) command.Parameters.AddWithValue("@payload", payload);
        command.ExecuteNonQuery();
    }
}
