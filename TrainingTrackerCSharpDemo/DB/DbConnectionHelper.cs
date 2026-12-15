// Module Name: DbConnectionHelper.cs
// Purpose: Centralized MySQL and OrmLite connection factory helper.
// Description: Manages database connections using the connection string from App.config via
//              AppConfigHelper, exposing both OrmLite IDbConnection and raw MySqlConnection.
// Author: Milan Bhadarka

using System.Data;
using MySql.Data.MySqlClient;
using ServiceStack.OrmLite;
using TrainingTrackerCSharpDemo.Helpers;

namespace TrainingTrackerCSharpDemo.DB
{
    /// <summary>
    /// Provides OrmLite and native ADO.NET MySqlConnection instances backed by App.config.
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
        /// 2. Returns ready-to-use database connection.
        /// </remarks>
        /// <returns>Opened IDbConnection.</returns>
        public static IDbConnection OpenOrmLiteConnection()
        {
            return Factory.OpenDbConnection();
        }

        /// <summary>
        /// Opens and returns a native ADO.NET MySqlConnection for custom SQL queries.
        /// </summary>
        /// <remarks>
        /// Called from: DbProgress, DbDiscussion
        /// Process Logic:
        /// 1. Reads connection string from AppConfigHelper.
        /// 2. Instantiates and opens MySqlConnection.
        /// 3. Returns opened connection.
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
