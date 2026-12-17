// Module Name: DbConnectionHelper.cs
// Purpose: Centralized database factory exposing OrmLite IDbConnection and ADO.NET MySqlConnection.
// Description: Connects to the isolated 'training_tracker_api_demo' database using credentials
//              read dynamically from App.config via AppConfigHelper.
// Author: Milan Bhadarka

using System.Data;
using MySql.Data.MySqlClient;
using ServiceStack.OrmLite;
using TrainingTrackerApiFramework.Helpers;

namespace TrainingTrackerApiFramework.DB
{
    /// <summary>
    /// Provides OrmLite and native MySQL database connections.
    /// </summary>
    public static class DbConnectionHelper
    {
        private static readonly OrmLiteConnectionFactory Factory =
            new OrmLiteConnectionFactory(AppConfigHelper.GetConnectionString(), MySqlDialect.Provider);

        /// <summary>
        /// Opens and returns an active OrmLite IDbConnection.
        /// </summary>
        /// <remarks>
        /// Called from: BL classes (BLAuth, BLBatch, BLModule, BLProgress, BLDiscussion)
        /// Process Logic:
        /// 1. Invokes singleton OrmLiteConnectionFactory.OpenDbConnection().
        /// </remarks>
        /// <returns>Opened IDbConnection.</returns>
        public static IDbConnection OpenOrmLiteConnection()
        {
            return Factory.OpenDbConnection();
        }

        /// <summary>
        /// Opens and returns a native MySqlConnection for custom JOIN/GROUP BY/paged SQL queries.
        /// </summary>
        /// <remarks>
        /// Called from: DbBatch, DbProgress, DbDiscussion, DbSchemaInitializer
        /// Process Logic:
        /// 1. Reads connection string from AppConfigHelper.
        /// 2. Opens and returns MySqlConnection.
        /// </remarks>
        /// <returns>Opened MySqlConnection.</returns>
        public static MySqlConnection OpenMySqlConnection()
        {
            var conn = new MySqlConnection(AppConfigHelper.GetConnectionString());
            conn.Open();
            return conn;
        }
    }
}
