using Microsoft.Extensions.Configuration;

namespace FreelanceMarketplace.Util;

public static class AppConfigReader
{
    private static readonly IConfigurationRoot Configuration;
    private static string _activeConnectionName = "DefaultConnection";

    static AppConfigReader()
    {
        Configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .Build();
    }

    public static void SetActiveConnectionName(string connectionName)
    {
        if (string.IsNullOrWhiteSpace(connectionName))
            throw new ArgumentException("Connection name cannot be empty.");
        _activeConnectionName = connectionName;
    }

    public static string GetConnectionString(string? name = null)
    {
        string targetName = name ?? _activeConnectionName;
        string? connStr = Configuration.GetConnectionString(targetName);
        if (string.IsNullOrWhiteSpace(connStr))
        {
            throw new InvalidOperationException($"Connection string '{targetName}' not found in appsettings.json.");
        }
        return connStr;
    }
}