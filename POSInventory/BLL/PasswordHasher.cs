using System;
using System.Security.Cryptography;

namespace POSInventory.BLL
{
    public static class PasswordHasher
    {
        private const int SaltSize = 16;
        private const int KeySize = 32;
        private const int Iterations = 120000;

        public static string Hash(string password)
        {
            byte[] salt = new byte[SaltSize];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations))
            {
                byte[] key = pbkdf2.GetBytes(KeySize);
                return "PBKDF2$" + Iterations + "$" +
                    Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(key);
            }
        }

        public static bool Verify(string password, string stored)
        {
            if (String.IsNullOrWhiteSpace(stored)) return false;
            string[] parts = stored.Split('$');
            if (parts.Length != 4 || parts[0] != "PBKDF2") return false;
            int iterations;
            if (!Int32.TryParse(parts[1], out iterations) || iterations < 10000) return false;
            byte[] salt, expected;
            try { salt = Convert.FromBase64String(parts[2]); expected = Convert.FromBase64String(parts[3]); }
            catch { return false; }
            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterations))
            {
                byte[] actual = pbkdf2.GetBytes(expected.Length);
                int diff = actual.Length ^ expected.Length;
                for (int i = 0; i < actual.Length && i < expected.Length; i++) diff |= actual[i] ^ expected[i];
                return diff == 0;
            }
        }
    }
}
