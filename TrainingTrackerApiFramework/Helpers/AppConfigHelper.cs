// Module Name: AppConfigHelper.cs
// Purpose: Centralized configuration reader backed by App.config.
// Description: Reads MySQL connection strings, JWT signing settings, API base URL, and CORS policy
//              from App.config using System.Configuration.ConfigurationManager.
// Author: Milan Bhadarka

using System;
using System.Collections.Generic;
using System.Configuration;

namespace TrainingTrackerApiFramework.Helpers
{
    /// <summary>
    /// Reads strongly typed environment and security configuration values from App.config.
    /// </summary>
    public static class AppConfigHelper
    {
        /// <summary>
        /// Gets the MySQL connection string configured under 'TrainingTrackerApiDb'.
        /// </summary>
        /// <remarks>
        /// Called from: DbConnectionHelper
        /// Process Logic:
        /// 1. Reads connectionStrings["TrainingTrackerApiDb"] from App.config.
        /// 2. Throws ConfigurationErrorsException if missing or empty.
        /// </remarks>
        /// <returns>MySQL connection string.</returns>
        public static string GetConnectionString()
        {
            string? conn = ConfigurationManager.ConnectionStrings["TrainingTrackerApiDb"]?.ConnectionString;
            if (string.IsNullOrWhiteSpace(conn))
            {
                throw new ConfigurationErrorsException("Connection string 'TrainingTrackerApiDb' is missing in App.config.");
            }
            return conn!;
        }

        /// <summary>
        /// Builds a server-only MySQL connection string without Database=... for schema creation.
        /// </summary>
        /// <remarks>
        /// Called from: DbSchemaInitializer
        /// Process Logic:
        /// 1. Splits App.config connection string by semicolons.
        /// 2. Strips the Database= segment and rejoins remaining tokens.
        /// </remarks>
        /// <returns>Server-level MySQL connection string.</returns>
        public static string GetServerConnectionString()
        {
            string fullConn = GetConnectionString();
            string[] parts = fullConn.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            var filtered = new List<string>();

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
        /// Reads the target demo database name from appSettings.
        /// </summary>
        /// <remarks>
        /// Called from: DbSchemaInitializer, CLDiagnosticsController
        /// Process Logic:
        /// 1. Reads TargetDatabase key or defaults to 'training_tracker_api_demo'.
        /// </remarks>
        /// <returns>Target database name.</returns>
        public static string GetTargetDatabaseName()
        {
            return ConfigurationManager.AppSettings["TargetDatabase"] ?? "training_tracker_api_demo";
        }

        /// <summary>
        /// Reads the OWIN HTTP listener base URL from appSettings.
        /// </summary>
        /// <remarks>
        /// Called from: Program.StartWebApiServer()
        /// Process Logic:
        /// 1. Reads ApiBaseUrl or defaults to http://localhost:5050.
        /// </remarks>
        /// <returns>Base HTTP URL.</returns>
        public static string GetApiBaseUrl()
        {
            return ConfigurationManager.AppSettings["ApiBaseUrl"] ?? "http://localhost:5050";
        }

        /// <summary>
        /// Reads the symmetric HMAC-SHA256 JWT secret key from appSettings.
        /// </summary>
        /// <remarks>
        /// Called from: JwtHelper
        /// Process Logic:
        /// 1. Reads JwtSecretKey from appSettings and validates minimum 32-character length.
        /// </remarks>
        /// <returns>JWT signing key string.</returns>
        public static string GetJwtSecretKey()
        {
            string? key = ConfigurationManager.AppSettings["JwtSecretKey"];
            if (string.IsNullOrWhiteSpace(key) || key!.Length < 32)
            {
                throw new ConfigurationErrorsException("App.config 'JwtSecretKey' must be at least 32 characters.");
            }
            return key;
        }

        /// <summary>
        /// Reads JWT Issuer claim value from appSettings.
        /// </summary>
        /// <remarks>
        /// Called from: JwtHelper
        /// Process Logic:
        /// 1. Reads JwtIssuer key from App.config.
        /// </remarks>
        /// <returns>Issuer identifier string.</returns>
        public static string GetJwtIssuer()
        {
            return ConfigurationManager.AppSettings["JwtIssuer"] ?? "TrainingTrackerApiFramework";
        }

        /// <summary>
        /// Reads JWT Audience claim value from appSettings.
        /// </summary>
        /// <remarks>
        /// Called from: JwtHelper
        /// Process Logic:
        /// 1. Reads JwtAudience key from App.config.
        /// </remarks>
        /// <returns>Audience identifier string.</returns>
        public static string GetJwtAudience()
        {
            return ConfigurationManager.AppSettings["JwtAudience"] ?? "TrainingTrackerClients";
        }

        /// <summary>
        /// Reads JWT token expiration duration in hours from appSettings.
        /// </summary>
        /// <remarks>
        /// Called from: JwtHelper.GenerateToken()
        /// Process Logic:
        /// 1. Parses JwtExpiryHours or defaults to 8 hours.
        /// </remarks>
        /// <returns>Token lifetime in hours.</returns>
        public static int GetJwtExpiryHours()
        {
            return int.TryParse(ConfigurationManager.AppSettings["JwtExpiryHours"], out int hrs) && hrs > 0
                ? hrs
                : 8;
        }

        /// <summary>
        /// Reads allowed CORS origins configuration string from appSettings.
        /// </summary>
        /// <remarks>
        /// Called from: Startup.Configuration()
        /// Process Logic:
        /// 1. Reads CorsAllowedOrigins setting or defaults to '*'.
        /// </remarks>
        /// <returns>Comma-separated allowed origins or '*'.</returns>
        public static string GetCorsAllowedOrigins()
        {
            return ConfigurationManager.AppSettings["CorsAllowedOrigins"] ?? "*";
        }
    }
}
