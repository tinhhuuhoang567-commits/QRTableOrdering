using System;
using System.Security.Cryptography;

namespace QRTableOrdering.Security
{
    /// <summary>PBKDF2 password hashing with a per-password cryptographic salt.</summary>
    public static class PasswordHasher
    {
        private const int Iterations = 100000;
        private const int SaltSize = 16;
        private const int HashSize = 32;

        public static string Hash(string password)
        {
            if (String.IsNullOrWhiteSpace(password) || password.Length < 10)
                throw new ArgumentException("Password must contain at least 10 characters.", "password");
            byte[] salt = new byte[SaltSize];
            using (var random = RandomNumberGenerator.Create()) random.GetBytes(salt);
            byte[] hash;
            using (var derive = new Rfc2898DeriveBytes(password, salt, Iterations)) hash = derive.GetBytes(HashSize);
            return "PBKDF2-SHA1$" + Iterations + "$" + Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(hash);
        }

        public static bool Verify(string password, string storedHash)
        {
            if (String.IsNullOrEmpty(password) || String.IsNullOrEmpty(storedHash)) return false;
            string[] parts = storedHash.Split('$');
            if (parts.Length != 4 || parts[0] != "PBKDF2-SHA1") return false;
            int iterations;
            byte[] salt, expected;
            if (!Int32.TryParse(parts[1], out iterations) || iterations < 10000 || iterations > 1000000) return false;
            try { salt = Convert.FromBase64String(parts[2]); expected = Convert.FromBase64String(parts[3]); }
            catch (FormatException) { return false; }
            if (salt.Length != SaltSize || expected.Length != HashSize) return false;
            byte[] actual;
            using (var derive = new Rfc2898DeriveBytes(password, salt, iterations)) actual = derive.GetBytes(expected.Length);
            return FixedTimeEquals(actual, expected);
        }

        private static bool FixedTimeEquals(byte[] left, byte[] right)
        {
            if (left == null || right == null || left.Length != right.Length) return false;
            int diff = 0;
            for (int i = 0; i < left.Length; i++) diff |= left[i] ^ right[i];
            return diff == 0;
        }
    }
}
