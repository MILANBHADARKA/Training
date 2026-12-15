// Module Name: JwtTokenService.cs
// Purpose: JSON Web Token (JWT) generation and validation service.
// Description: Implements HMAC-SHA256 signed JWT creation with standard and custom claims,
//              token expiration handling, and cryptographic signature validation.
// Author: Milan Bhadarka

using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BasicApiDemoFramework.Models;
using Microsoft.IdentityModel.Tokens;

namespace BasicApiDemoFramework.Services
{
    /// <summary>
    /// Handles JWT cryptographic creation, claim population, and signature verification.
    /// </summary>
    public static class JwtTokenService
    {
        /// <summary>
        /// Symmetric secret key used for HMAC-SHA256 signing (must be at least 256 bits / 32 characters).
        /// </summary>
        public const string SecretKey = "MilanBhadarka_TrainingTracker_SecretKey_2026_SecureKey!";

        /// <summary>
        /// The authoritative token issuer string.
        /// </summary>
        public const string Issuer = "TrainingTrackerApi";

        /// <summary>
        /// The intended recipient audience string.
        /// </summary>
        public const string Audience = "TrainingTrackerClients";

        /// <summary>
        /// Generates a signed JWT bearer token for an authenticated member.
        /// </summary>
        /// <remarks>
        /// Called from: AuthController.Login()
        /// Process Logic:
        /// 1. Builds security claims (NameIdentifier, Name, Email, Role, BatchId).
        /// 2. Sets token expiration to 8 hours from now.
        /// 3. Signs token with SymmetricSecurityKey using HMAC-SHA256.
        /// 4. Serializes token into compact string format.
        /// </remarks>
        /// <param name="member">The authenticated member entity.</param>
        /// <param name="roleName">The assigned role name (Admin, Reconciler, Trainee).</param>
        /// <returns>Tuple containing compact token string and expiration timestamp.</returns>
        public static (string Token, DateTime ExpiresAt) GenerateToken(Member member, string roleName)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var keyBytes = Encoding.UTF8.GetBytes(SecretKey);
            var expiresAt = DateTime.UtcNow.AddHours(8);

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
                Issuer = Issuer,        
                Audience = Audience,      
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(keyBytes),
                    SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            string tokenString = tokenHandler.WriteToken(token);

            return (tokenString, expiresAt);
        }

        /// <summary>
        /// Validates an incoming JWT token string and extracts its claims principal.
        /// </summary>
        /// <remarks>
        /// Called from: JwtAuthenticationFilter.AuthenticateAsync()
        /// Process Logic:
        /// 1. Constructs TokenValidationParameters with issuer, audience, and signing key.
        /// 2. Executes ValidateToken() to verify signature and expiry.
        /// 3. Returns the resulting ClaimsPrincipal if valid; returns null if token is forged or expired.
        /// </remarks>
        /// <param name="token">Compact raw JWT token string.</param>
        /// <returns>Validated ClaimsPrincipal or null on validation failure.</returns>
        public static ClaimsPrincipal? ValidateToken(string token)
        {
            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
                var keyBytes = Encoding.UTF8.GetBytes(SecretKey);

                var validationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
                    ValidateIssuer = true,
                    ValidIssuer = Issuer,
                    ValidateAudience = true,
                    ValidAudience = Audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(5)
                };

                var principal = tokenHandler.ValidateToken(token, validationParameters, out _);
                return principal;
            }
            catch
            {
                // Return null if token has expired or signature is invalid
                return null;
            }
        }
    }
}
