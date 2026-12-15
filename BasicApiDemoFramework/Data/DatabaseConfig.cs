// Module Name: DatabaseConfig.cs
// Purpose: MySQL database connection factory configuration using ServiceStack.OrmLite.
// Description: Manages the lifecycle of database connections to the dedicated demo database
//              'training_demo_api_db' hosted on local MySQL.
// Author: Milan Bhadarka

using System.Data;
using ServiceStack.OrmLite;

namespace BasicApiDemoFramework.Data
{
    /// <summary>
    /// Provides centralized access to the OrmLite database connection factory.
    /// </summary>
    public static class DatabaseConfig
    {
        /// <summary>
        /// Connection string targeting the isolated demo database.
        /// </summary>
        public const string ConnectionString = "Server=localhost;Database=training_demo_api_db;Uid=Admin;Pwd=gs@123;";

        /// <summary>
        /// Singleton OrmLite connection factory instance.
        /// </summary>
        private static readonly OrmLiteConnectionFactory Factory =
            new OrmLiteConnectionFactory(ConnectionString, MySqlDialect.Provider);

        /// <summary>
        /// Opens and returns a new active MySQL database connection.
        /// </summary>
        /// <remarks>
        /// Called from: DatabaseInitializer, Repositories, Controllers
        /// Process Logic:
        /// 1. Uses singleton factory to spawn a new IDbConnection.
        /// 2. Returns the opened connection ready for queries.
        /// </remarks>
        /// <returns>Active IDbConnection.</returns>
        public static IDbConnection OpenDbConnection()
        {
            return Factory.OpenDbConnection();
        }
    }
}
