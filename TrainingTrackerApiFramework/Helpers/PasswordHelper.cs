// Module Name: PasswordHelper.cs
// Purpose: Cryptographic PBKDF2 password hashing and constant-time verification utility.
// Description: Uses Rfc2898DeriveBytes (PBKDF2 with SHA-256 and 16-byte random salt) compatible
//              with .NET Framework 4.8 so passwords are never persisted or verified in plain text.
// Author: Milan Bhadarka

using System;
using System.Security.Cryptography;

namespace TrainingTrackerApiFramework.Helpers
{
    /// <summary>
    /// Provides salted PBKDF2 password hashing and verification for .NET Framework 4.8.
    /// </summary>
    public static class PasswordHelper
    {
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int Iterations = 100000;

        /// <summary>
        /// Hashes a plain password using a unique random 16-byte salt and PBKDF2-SHA256.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth.Presave(), DbSchemaInitializer
        /// Process Logic:
        /// 1. Generates 16 cryptographically random salt bytes.
        /// 2. Derives 32-byte key via Rfc2898DeriveBytes (100,000 iterations, SHA-256).
        /// 3. Formats output as 'iterations.saltBase64.hashBase64'.
        /// </remarks>
        /// <param name="plainPassword">Raw user password.</param>
        /// <returns>Salted PBKDF2 hash string.</returns>
        public static string HashPassword(string plainPassword)
        {
            if (string.IsNullOrEmpty(plainPassword))
            {
                throw new ArgumentException("Password cannot be empty.", nameof(plainPassword));
            }

            byte[] salt = new byte[SaltSize];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(salt);
            }

            byte[] hash;
            using (var pbkdf2 = new Rfc2898DeriveBytes(plainPassword, salt, Iterations, HashAlgorithmName.SHA256))
            {
                hash = pbkdf2.GetBytes(HashSize);
            }

            return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
        }

        /// <summary>
        /// Verifies a plain password attempt against a stored PBKDF2 hash in constant time.
        /// </summary>
        /// <remarks>
        /// Called from: BLAuth.Authenticate()
        /// Process Logic:
        /// 1. Parses iterations, salt, and expected hash bytes.
        /// 2. Re-computes PBKDF2 hash from candidate password and stored salt.
        /// 3. Compares hashes via constant-time XOR comparison.
        /// </remarks>
        /// <param name="plainPassword">Candidate login password.</param>
        /// <param name="storedHash">Stored PBKDF2 hash from database.</param>
        /// <returns>True if password matches; otherwise false.</returns>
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

            byte[] actualHash;
            using (var pbkdf2 = new Rfc2898DeriveBytes(plainPassword, salt, iterations, HashAlgorithmName.SHA256))
            {
                actualHash = pbkdf2.GetBytes(expectedHash.Length);
            }

            return FixedTimeEquals(actualHash, expectedHash);
        }

        /// <summary>
        /// Constant-time byte array comparison preventing timing attacks.
        /// </summary>
        /// <remarks>
        /// Called from: PasswordHelper.VerifyPassword()
        /// Process Logic:
        /// 1. Accumulates bitwise XOR differences across all indices before returning.
        /// </remarks>
        /// <param name="left">Computed hash bytes.</param>
        /// <param name="right">Stored hash bytes.</param>
        /// <returns>True when both byte arrays are equal.</returns>
        private static bool FixedTimeEquals(byte[] left, byte[] right)
        {
            if (left.Length != right.Length)
            {
                return false;
            }

            int diff = 0;
            for (int i = 0; i < left.Length; i++)
            {
                diff |= left[i] ^ right[i];
            }

            return diff == 0;
        }
    }
}
