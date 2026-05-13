using Npgsql;

namespace FiguritasProject.Services;

public static class DatabaseConnection
{
    private const string Host = "aws-1-us-east-2.pooler.supabase.com";
    private const int Port = 5432;
    private const string Database = "postgres";
    private const string Username = "postgres.cdkqxugebskedywwutct";
    private const string Password = "figuritasTrackerpass132";

    public static string GetConnectionString()
    {
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = Host,
            Port = Port,
            Database = Database,
            Username = Username,
            Password = Password,
            Pooling = true,
            MinPoolSize = 1,
            MaxPoolSize = 10,
            SslMode = SslMode.Require
        };

        return builder.ConnectionString;
    }

    public static NpgsqlConnection CreateConnection()
    {
        return new NpgsqlConnection(GetConnectionString());
    }
}
