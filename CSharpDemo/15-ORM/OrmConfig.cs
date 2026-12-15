// Module Name: OrmConfig
// Purpose: Centralized database connectivity and dialect configuration for ServiceStack.OrmLite.
// Description: Manages the shared OrmLiteConnectionFactory singleton, guarantees database existence on the local MySQL server, and dispenses connections.
// Author: Milan Bhadarka

using System;
using System.Data;
using MySql.Data.MySqlClient;
using ServiceStack.OrmLite;

namespace CSharpDemo.ORM;

/// <summary>
/// Central configuration provider for all ORMLite demonstration modules.
/// </summary>
public static class OrmConfig
{
    /// <summary>
    /// Administrative connection string used for server-level queries and database creation.
    /// </summary>
    public const string ServerConnString = "Server=localhost;Uid=root;Pwd=root;";

    /// <summary>
    /// Application connection string pointing specifically to the demonstration database.
    /// </summary>
    public const string DbConnString = "Server=localhost;Database=temp_db;Uid=root;Pwd=root;";

    /// <summary>
    /// Cached instance of the thread-safe connection factory.
    /// </summary>
    private static OrmLiteConnectionFactory? _factory;

    /// <summary>
    /// Gets the shared singleton <see cref="OrmLiteConnectionFactory"/> configured with MySQL dialect.
    /// </summary>
    public static OrmLiteConnectionFactory Factory
    {
        get
        {
            if (_factory == null)
            {
                EnsureDatabaseExists();
                _factory = new OrmLiteConnectionFactory(DbConnString, MySqlDialect.Provider);
            }
            return _factory;
        }
    }

    /// <summary>
    /// Verifies that the temp_db database exists on the local MySQL server, creating it if absent.
    /// </summary>
    /// <remarks>
    /// Called from: OrmConfig.Factory getter.
    /// </remarks>
    public static void EnsureDatabaseExists()
    {
        try
        {
            using var serverConn = new MySqlConnection(ServerConnString);
            serverConn.Open();
            using var cmd = serverConn.CreateCommand();
            cmd.CommandText = "CREATE DATABASE IF NOT EXISTS temp_db;";
            cmd.ExecuteNonQuery();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[OrmConfig Warning] Failed to verify temp_db: {ex.Message}");
        }
    }

    /// <summary>
    /// Opens and returns a new <see cref="IDbConnection"/> instance from the underlying connection pool.
    /// </summary>
    /// <remarks>
    /// Called from: All ORMLite demo classes.
    /// Best Practice: Always wrap the returned connection in a 'using' statement.
    /// </remarks>
    /// <returns>An open database connection targeting temp_db.</returns>
    public static IDbConnection OpenDb()
    {
        return Factory.Open();
    }
}
