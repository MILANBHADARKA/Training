// Module Name: JwtHelper.cs
// Purpose: JWT creation and signature validation backed by App.config security parameters.
// Description: Signs HMAC-SHA256 JWT tokens embedding member ID, name, email, role, and batchId
//              claims, and validates incoming Bearer tokens with Issuer, Audience, and Expiry checks.
// Author: Milan Bhadarka

using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using TrainingTrackerApiFramework.Models.POCO;

namespace TrainingTrackerApiFramework.Helpers
{
    /// <summary>
    /// Handles JWT token generation and verification using App.config parameters.
    /// </summary>
    public static class JwtHelper
    {
        /// <summary>
        /// Generates a signed JWT token for an authenticated Member.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth.Authenticate()
        /// Process Logic:
        /// 1. Loads SecretKey, Issuer, Audience, and ExpiryHours from AppConfigHelper.
        /// 2. Creates ClaimsIdentity with NameIdentifier, Name, Email, Role, and batchId claims.
        /// 3. Signs token with HMAC-SHA256 and returns token string + expiry timestamp.
        /// </remarks>
        /// <param name="member">Authenticated Member POCO.</param>
        /// <param name="roleName">Resolved role name.</param>
        /// <returns>Tuple of compact JWT string and UTC expiration DateTime.</returns>
        public static (string Token, DateTime ExpiresAt) GenerateToken(Member member, string roleName)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            byte[] keyBytes = Encoding.UTF8.GetBytes(AppConfigHelper.GetJwtSecretKey());
            DateTime expiresAt = DateTime.UtcNow.AddHours(AppConfigHelper.GetJwtExpiryHours());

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
                Issuer = AppConfigHelper.GetJwtIssuer(),
                Audience = AppConfigHelper.GetJwtAudience(),
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(keyBytes),
                    SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return (tokenHandler.WriteToken(token), expiresAt);
        }

        /// <summary>
        /// Validates an incoming compact JWT string and returns the verified ClaimsPrincipal.
        /// </summary>
        /// <remarks>
        /// Called from: JwtAuthenticationFilter.AuthenticateAsync()
        /// Process Logic:
        /// 1. Builds TokenValidationParameters from App.config settings.
        /// 2. Verifies HMAC signature, Issuer, Audience, and token expiration.
        /// 3. Returns ClaimsPrincipal when valid; null when invalid or expired.
        /// </remarks>
        /// <param name="token">Compact JWT string.</param>
        /// <returns>Validated ClaimsPrincipal or null.</returns>
        public static ClaimsPrincipal? ValidateToken(string token)
        {
            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
                byte[] keyBytes = Encoding.UTF8.GetBytes(AppConfigHelper.GetJwtSecretKey());

                var validationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
                    ValidateIssuer = true,
                    ValidIssuer = AppConfigHelper.GetJwtIssuer(),
                    ValidateAudience = true,
                    ValidAudience = AppConfigHelper.GetJwtAudience(),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(2)
                };

                return tokenHandler.ValidateToken(token, validationParameters, out _);
            }
            catch
            {
                return null;
            }
        }
    }
}
