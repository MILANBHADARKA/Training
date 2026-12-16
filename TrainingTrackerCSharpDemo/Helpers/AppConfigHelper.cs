// Module Name: AppConfigHelper.cs
// Purpose: Reads database connection strings and application settings from App.config.
// Description: Centralizes configuration retrieval using System.Configuration.ConfigurationManager
//              so secrets and server connection strings are never hardcoded in C# classes.
// Author: Milan Bhadarka

using System;
using System.Configuration;

namespace TrainingTrackerCSharpDemo.Helpers
{
    /// <summary>
    /// Provides strongly typed access to configuration entries stored in App.config.
    /// </summary>
    public static class AppConfigHelper
    {
        /// <summary>
        /// Gets the MySQL connection string configured under 'TrainingTrackerDb'.
        /// </summary>
        /// <remarks>
        /// Called from: DbConnectionHelper
        /// Process Logic:
        /// 1. Reads connectionStrings["TrainingTrackerDb"] via ConfigurationManager.
        /// 2. Validates that the setting exists and is not blank.
        /// 3. Returns the connection string.
        /// </remarks>
        /// <returns>MySQL connection string.</returns>
        public static string GetConnectionString()
        {
            string? conn = ConfigurationManager.ConnectionStrings["TrainingTrackerDb"]?.ConnectionString;
            if (string.IsNullOrWhiteSpace(conn))
            {
                throw new ConfigurationErrorsException("Connection string 'TrainingTrackerDb' is missing in App.config.");
            }
            return conn!;
        }

        /// <summary>
        /// Builds a server-level MySQL connection string without specifying a database name
        /// so schema bootstrap can run CREATE DATABASE IF NOT EXISTS.
        /// </summary>
        /// <remarks>
        /// Called from: DbSchemaInitializer
        /// Process Logic:
        /// 1. Reads full connection string from App.config.
        /// 2. Splits segments and strips out the Database=... portion.
        /// 3. Returns server-level connection string.
        /// </remarks>
        /// <returns>Server-only MySQL connection string.</returns>
        public static string GetServerConnectionString()
        {
            string fullConn = GetConnectionString();
            string[] parts = fullConn.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            var filtered = new System.Collections.Generic.List<string>();

            foreach (string part in parts)
            {
                if (!part.Trim().StartsWith("Database=", StringComparison.OrdinalIgnoreCase))
                {
                    filtered.Add(part.Trim());
                }
            }

            return string.Join(";", filtered) + ";";
        }

        /// <summary>
        /// Reads the target demo database name from App.config appSettings.
        /// </summary>
        /// <remarks>
        /// Called from: DbSchemaInitializer
        /// Process Logic:
        /// 1. Looks up 'TargetDatabase' key in appSettings.
        /// 2. Defaults to 'training_tracker_csharp_demo' if omitted.
        /// </remarks>
        /// <returns>Database schema name.</returns>
        public static string GetTargetDatabaseName()
        {
            return ConfigurationManager.AppSettings["TargetDatabase"] ?? "training_tracker_csharp_demo";
        }

        /// <summary>
        /// Determines whether educational BL lifecycle trace logs should be printed in terminal.
        /// </summary>
        /// <remarks>
        /// Called from: BL classes and Program
        /// Process Logic:
        /// 1. Reads 'ShowLifecycleTrace' flag from appSettings.
        /// 2. Parses boolean value safely.
        /// </remarks>
        /// <returns>True if lifecycle tracing is enabled.</returns>
        public static bool IsLifecycleTraceEnabled()
        {
            string? val = ConfigurationManager.AppSettings["ShowLifecycleTrace"];
            return bool.TryParse(val, out bool enabled) && enabled;
        }
    }
}
