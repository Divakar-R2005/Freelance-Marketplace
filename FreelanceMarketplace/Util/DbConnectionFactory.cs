using Microsoft.Data.SqlClient;

namespace FreelanceMarketplace.Util;

public static class DbConnectionFactory
{
    private static SqlConnection? _sharedConnection;

    /// <summary>
    /// Returns a SqlConnection configured from appsettings.json.
    /// Creates a new open connection if the static connection is null or closed.
    /// </summary>
    public static SqlConnection GetConnection()
    {
        string connectionString = AppConfigReader.GetConnectionString();

        if (_sharedConnection == null || _sharedConnection.State == System.Data.ConnectionState.Closed)
        {
            _sharedConnection = new SqlConnection(connectionString);
        }

        return _sharedConnection;
    }

    /// <summary>
    /// Creates a fresh SqlConnection instance (recommended for multi-step transactions and concurrent operations).
    /// </summary>
    public static SqlConnection CreateNewConnection()
    {
        return new SqlConnection(AppConfigReader.GetConnectionString());
    }
}