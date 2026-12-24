// Module Name: JwtHelper.cs
// Purpose: DI-injected JWT token generator backed by IOptions<JwtOptions>.
// Description: Signs HMAC-SHA256 JWT tokens carrying MemberId, Name, Email, Role, and batchId claims.
//              Incoming validation is performed natively by AddJwtBearer middleware in Program.cs.
// Author: Milan Bhadarka

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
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
        /// Generates a compact short-lived signed JWT access token and UTC expiry timestamp.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth.Authenticate(), BLAuth.RefreshAccessToken()
        /// Process Logic:
        /// 1. Builds ClaimsIdentity with NameIdentifier, Name, Email, Role, and batchId claims.
        /// 2. Signs token using SymmetricSecurityKey (HMAC-SHA256) from IOptions&lt;JwtOptions&gt;.
        /// 3. Uses AccessTokenExpiryMinutes (default 15 minutes).
        /// </remarks>
        /// <param name="member">Authenticated Member POCO.</param>
        /// <param name="roleName">Resolved role name.</param>
        /// <returns>Tuple of token string and expiration DateTime (UTC).</returns>
        public (string Token, DateTime ExpiresAt) GenerateToken(Member member, string roleName)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            byte[] keyBytes = Encoding.UTF8.GetBytes(_options.SecretKey);
            DateTime expiresAt = DateTime.UtcNow.AddMinutes(_options.AccessTokenExpiryMinutes);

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

        /// <summary>
        /// Generates a cryptographically secure 64-byte opaque refresh token and UTC expiry.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth.Authenticate(), BLAuth.RefreshAccessToken()
        /// Process Logic:
        /// 1. Generates 64 random bytes using RandomNumberGenerator.
        /// 2. Base64-encodes raw token to return to client (only SHA-256 hash is stored in DB).
        /// 3. Sets expiration using RefreshTokenExpiryDays from IOptions&lt;JwtOptions&gt;.
        /// </remarks>
        /// <returns>Tuple of raw opaque token string and UTC expiry DateTime.</returns>
        public (string RefreshToken, DateTime ExpiresAt) GenerateRefreshToken()
        {
            byte[] randomBytes = RandomNumberGenerator.GetBytes(64);
            string token = Convert.ToBase64String(randomBytes);
            DateTime expiresAt = DateTime.UtcNow.AddDays(_options.RefreshTokenExpiryDays);
            return (token, expiresAt);
        }

        /// <summary>
        /// Computes the lowercase hex SHA-256 hash of a raw refresh token for safe DB storage.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth.IssueTokenPair(), BLAuth.RefreshAccessToken(), BLAuth.Logout()
        /// </remarks>
        /// <param name="rawRefreshToken">Raw opaque refresh token string.</param>
        /// <returns>64-character hex SHA-256 hash string.</returns>
        public string HashRefreshToken(string rawRefreshToken)
        {
            byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawRefreshToken));
            return Convert.ToHexString(hashBytes).ToLowerInvariant();
        }
    }
}
