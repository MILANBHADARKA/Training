// Module Name: AppOptions.cs
// Purpose: Strongly typed configuration POCOs for the ASP.NET Core Options Pattern (IOptions<T>).
// Description: Binds appsettings.json sections (JwtSettings, DatabaseSettings, CorsSettings) into
//              validated C# objects injected via DI without magic string lookups.
// Author: Milan Bhadarka

namespace TrainingTrackerApiCore.Models.Options
{
    /// <summary>
    /// Options bound from the 'JwtSettings' section in appsettings.json.
    /// </summary>
    public class JwtOptions
    {
        public const string SectionName = "JwtSettings";

        /// <summary>
        /// Gets or sets the symmetric HMAC-SHA256 signing key (minimum 32 characters).
        /// </summary>
        public string SecretKey { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the token issuer claim ('iss').
        /// </summary>
        public string Issuer { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the token audience claim ('aud').
        /// </summary>
        public string Audience { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets token lifetime in hours.
        /// </summary>
        public int ExpiryHours { get; set; } = 8;
    }

    /// <summary>
    /// Options bound from the 'DatabaseSettings' section in appsettings.json.
    /// </summary>
    public class DatabaseOptions
    {
        public const string SectionName = "DatabaseSettings";

        /// <summary>
        /// Gets or sets the isolated demo MySQL schema name.
        /// </summary>
        public string TargetDatabase { get; set; } = "training_tracker_core_demo";
    }

    /// <summary>
    /// Options bound from the 'CorsSettings' section in appsettings.json.
    /// </summary>
    public class CorsOptionsConfig
    {
        public const string SectionName = "CorsSettings";

        /// <summary>
        /// Gets or sets allowed browser origins for CORS requests.
        /// </summary>
        public string[] AllowedOrigins { get; set; } = Array.Empty<string>();
    }
}
