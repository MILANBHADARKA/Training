// Module Name: PasswordHelper.cs
// Purpose: Salted PBKDF2-SHA256 password hashing and constant-time verification helper.
// Description: Uses modern .NET 8 cryptographic APIs so user credentials are never stored
//              or compared in plain text.
// Author: Milan Bhadarka

using System.Security.Cryptography;

namespace TrainingTrackerApiCore.Helpers
{
    /// <summary>
    /// Provides stateless PBKDF2 password hashing and verification (registered as Transient/Singleton or static).
    /// </summary>
    public class PasswordHelper
    {
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int Iterations = 100000;

        /// <summary>
        /// Hashes a plain password using a unique random salt and PBKDF2-SHA256.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth.Presave(), DbSchemaInitializer
        /// Process Logic:
        /// 1. Generates 16 cryptographically random salt bytes.
        /// 2. Computes 32-byte hash via Rfc2898DeriveBytes.Pbkdf2.
        /// 3. Formats output as 'iterations.saltBase64.hashBase64'.
        /// </remarks>
        /// <param name="plainPassword">Raw password string.</param>
        /// <returns>Encoded salted hash string.</returns>
        public string HashPassword(string plainPassword)
        {
            if (string.IsNullOrEmpty(plainPassword))
            {
                throw new ArgumentException("Password cannot be empty.", nameof(plainPassword));
            }

            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                plainPassword,
                salt,
                Iterations,
                HashAlgorithmName.SHA256,
                HashSize);

            return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
        }

        /// <summary>
        /// Verifies a plain password candidate against a stored salted PBKDF2 hash.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth.Authenticate()
        /// Process Logic:
        /// 1. Parses iterations, salt bytes, and stored hash bytes.
        /// 2. Re-computes hash using candidate password and compares via FixedTimeEquals.
        /// </remarks>
        /// <param name="plainPassword">Candidate login password.</param>
        /// <param name="storedHash">Stored PBKDF2 hash string.</param>
        /// <returns>True if valid; otherwise false.</returns>
        public bool VerifyPassword(string plainPassword, string storedHash)
        {
            if (string.IsNullOrEmpty(plainPassword) || string.IsNullOrEmpty(storedHash))
            {
                return false;
            }

            string[] parts = storedHash.Split('.');
            if (parts.Length != 3 || !int.TryParse(parts[0], out int iterations))
            {
                return false;
            }

            byte[] salt = Convert.FromBase64String(parts[1]);
            byte[] expectedHash = Convert.FromBase64String(parts[2]);

            byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(
                plainPassword,
                salt,
                iterations,
                HashAlgorithmName.SHA256,
                expectedHash.Length);

            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
    }
}
