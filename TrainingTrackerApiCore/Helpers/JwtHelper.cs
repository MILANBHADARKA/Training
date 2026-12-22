// Module Name: JwtHelper.cs
// Purpose: DI-injected JWT token generator backed by IOptions<JwtOptions>.
// Description: Signs HMAC-SHA256 JWT tokens carrying MemberId, Name, Email, Role, and batchId claims.
//              Incoming validation is performed natively by AddJwtBearer middleware in Program.cs.
// Author: Milan Bhadarka

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using TrainingTrackerApiCore.Models.Options;
using TrainingTrackerApiCore.Models.POCO;

namespace TrainingTrackerApiCore.Helpers
{
    /// <summary>
    /// Generates signed JWT Bearer tokens using strongly typed IOptions&lt;JwtOptions&gt;.
    /// </summary>
    public class JwtHelper
    {
        private readonly JwtOptions _options;

        /// <summary>
        /// Initializes a new instance of JwtHelper via ASP.NET Core Dependency Injection.
        /// </summary>
        /// <param name="options">Bound JwtSettings options.</param>
        public JwtHelper(IOptions<JwtOptions> options)
        {
            _options = options.Value;
        }

        /// <summary>
        /// Generates a compact signed JWT Bearer token and UTC expiry timestamp.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth.Authenticate()
        /// Process Logic:
        /// 1. Builds ClaimsIdentity with NameIdentifier, Name, Email, Role, and batchId claims.
        /// 2. Signs token using SymmetricSecurityKey (HMAC-SHA256) from IOptions&lt;JwtOptions&gt;.
        /// 3. Serializes token to compact string.
        /// </remarks>
        /// <param name="member">Authenticated Member POCO.</param>
        /// <param name="roleName">Resolved role name.</param>
        /// <returns>Tuple of token string and expiration DateTime.</returns>
        public (string Token, DateTime ExpiresAt) GenerateToken(Member member, string roleName)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            byte[] keyBytes = Encoding.UTF8.GetBytes(_options.SecretKey);
            DateTime expiresAt = DateTime.UtcNow.AddHours(_options.ExpiryHours);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, member.MemberId.ToString()),
                    new Claim(ClaimTypes.Name, member.MemberName),
                    new Claim(ClaimTypes.Email, member.Email),
                    new Claim(ClaimTypes.Role, roleName),
                    new Claim("batchId", member.BatchId?.ToString() ?? "0")
                }),
                Expires = expiresAt,
                Issuer = _options.Issuer,
                Audience = _options.Audience,
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(keyBytes),
                    SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return (tokenHandler.WriteToken(token), expiresAt);
        }
    }
}
