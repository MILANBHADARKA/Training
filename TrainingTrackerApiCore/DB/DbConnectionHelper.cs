// Module Name: DbConnectionHelper.cs
// Purpose: DI-managed MySQL and OrmLite connection factory backed by IConfiguration.
// Description: Reads 'TrainingTrackerCoreDb' from appsettings.json / Environment Variables via
//              IConfiguration and exposes both OrmLite IDbConnection and native MySqlConnection.
// Author: Milan Bhadarka

using System.Data;
using MySql.Data.MySqlClient;
using ServiceStack.OrmLite;

namespace TrainingTrackerApiCore.DB
{
    /// <summary>
    /// Provides OrmLite and ADO.NET MySQL connections injected via ASP.NET Core DI.
    /// </summary>
    public class DbConnectionHelper
    {
        private readonly string _connectionString;
        private readonly OrmLiteConnectionFactory _factory;

        /// <summary>
        /// Initializes DbConnectionHelper from ASP.NET Core IConfiguration.
        /// </summary>
        /// <param name="configuration">Application configuration root.</param>
        public DbConnectionHelper(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("TrainingTrackerCoreDb")
                ?? throw new InvalidOperationException("ConnectionStrings:TrainingTrackerCoreDb is missing in appsettings.json.");
            _factory = new OrmLiteConnectionFactory(_connectionString, MySqlDialect.Provider);
        }

        /// <summary>
        /// Gets the configured MySQL connection string.
        /// </summary>
        public string ConnectionString => _connectionString;

        /// <summary>
        /// Builds a server-only MySQL connection string without Database=... for schema creation.
        /// </summary>
        public string GetServerConnectionString()
        {
            var parts = _connectionString
                .Split(';', StringSplitOptions.RemoveEmptyEntries)
                .Where(p => !p.Trim().StartsWith("Database=", StringComparison.OrdinalIgnoreCase))
                .Select(p => p.Trim());

            return string.Join(";", parts) + ";";
        }

        /// <summary>
        /// Opens and returns an active OrmLite IDbConnection.
        /// </summary>
        public IDbConnection OpenOrmLiteConnection()
        {
            return _factory.OpenDbConnection();
        }

        /// <summary>
        /// Opens and returns a native MySqlConnection for custom JOIN/GROUP BY SQL queries.
        /// </summary>
        public async Task<MySqlConnection> OpenMySqlConnectionAsync()
        {
            var conn = new MySqlConnection(_connectionString);
            await conn.OpenAsync();
            return conn;
        }
    }
}
