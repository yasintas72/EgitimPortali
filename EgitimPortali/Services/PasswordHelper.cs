using System.Security.Cryptography;

namespace EgitimPortali.Services
{
    public static class PasswordHelper
    {
        private const int SaltSize = 16;          // 128-bit rastgele salt
        private const int KeySize = 32;           // 256-bit hash çıktısı
        private const int Iterations = 100_000;   // PBKDF2 iterasyon sayısı
        private const string Prefix = "PBKDF2";

        public static string HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                Iterations,
                HashAlgorithmName.SHA256,
                KeySize);

            return $"{Prefix}${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        }

        public static bool IsHashed(string? storedPassword)
        {
            return !string.IsNullOrWhiteSpace(storedPassword) &&
                   storedPassword.StartsWith($"{Prefix}$", StringComparison.Ordinal);
        }

        public static bool VerifyPassword(string inputPassword, string storedPassword)
        {
            if (string.IsNullOrEmpty(inputPassword) || string.IsNullOrEmpty(storedPassword))
                return false;

            if (!IsHashed(storedPassword))
                return storedPassword == inputPassword;

            var parts = storedPassword.Split('$');
            if (parts.Length != 4 || !int.TryParse(parts[1], out int iterations))
                return false;

            byte[] salt;
            byte[] storedHash;

            try
            {
                salt = Convert.FromBase64String(parts[2]);
                storedHash = Convert.FromBase64String(parts[3]);
            }
            catch (FormatException)
            {
                return false;
            }

            byte[] computedHash = Rfc2898DeriveBytes.Pbkdf2(
                inputPassword,
                salt,
                iterations,
                HashAlgorithmName.SHA256,
                storedHash.Length);

            return CryptographicOperations.FixedTimeEquals(computedHash, storedHash);
        }
    }
}