// Module Name: PasswordHelper.cs
// Purpose: Cryptographic password hashing and verification using salted PBKDF2.
// Description: Implements industry-standard PBKDF2-SHA256 key derivation with per-user
//              random 16-byte cryptographic salts and fixed-time verification so passwords
//              are never stored or compared in plain text.
// Author: Milan Bhadarka

using System;
using System.Security.Cryptography;

namespace TrainingTrackerCSharpDemo.Helpers
{
    /// <summary>
    /// Provides salted PBKDF2 password hashing and constant-time verification.
    /// </summary>
    public static class PasswordHelper
    {
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int Iterations = 100000;

        /// <summary>
        /// Hashes a plain-text password using a unique random salt and PBKDF2-SHA256.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth.Presave(), DbSchemaInitializer
        /// Process Logic:
        /// 1. Generates a cryptographically strong 16-byte random salt.
        /// 2. Derives a 32-byte hash via Rfc2898DeriveBytes with 100,000 SHA-256 iterations.
        /// 3. Encodes result as 'iterations.saltBase64.hashBase64' for single-column DB storage.
        /// </remarks>
        /// <param name="plainPassword">Raw password entered by user.</param>
        /// <returns>Formatted salted PBKDF2 password hash string.</returns>
        public static string HashPassword(string plainPassword)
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
        /// Verifies a plain-text login attempt against a stored salted PBKDF2 hash.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth.Login()
        /// Process Logic:
        /// 1. Splits stored hash into iterations, salt bytes, and expected hash bytes.
        /// 2. Re-derives hash from candidate password using stored salt and iterations.
        /// 3. Compares hashes using CryptographicOperations.FixedTimeEquals to block timing attacks.
        /// </remarks>
        /// <param name="plainPassword">Candidate password submitted during login.</param>
        /// <param name="storedHash">Stored hash string from database.</param>
        /// <returns>True if password matches stored hash; otherwise false.</returns>
        public static bool VerifyPassword(string plainPassword, string storedHash)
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
