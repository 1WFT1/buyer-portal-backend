using Npgsql;

namespace BuyerPortal.Api;

internal static class PortalConnection
{
    public static string? Read(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Portal");
        var postgres = configuration.GetSection("RenderPostgres");
        if (!string.IsNullOrWhiteSpace(connectionString) || !postgres.Exists())
            return connectionString;

        return new NpgsqlConnectionStringBuilder
        {
            Host = ReadRequired(postgres, "Host"),
            Database = ReadRequired(postgres, "Database"),
            Username = ReadRequired(postgres, "Username"),
            Password = ReadRequired(postgres, "Password")
        }.ConnectionString;
    }

    private static string ReadRequired(IConfigurationSection postgres, string key) =>
        postgres[key] ?? throw new InvalidOperationException($"Missing PostgreSQL setting: {key}.");
}
