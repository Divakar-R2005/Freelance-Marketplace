using System.Security.Cryptography;
using System.Text;

namespace FreelanceMarketplace.Util;

public static class PasswordHasher
{
    public static string HashPassword(string plainTextPassword)
    {
        byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(plainTextPassword));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public static bool VerifyPassword(string plainTextPassword, string storedHash)
    {
        string computedHash = HashPassword(plainTextPassword);
        return string.Equals(computedHash, storedHash, StringComparison.OrdinalIgnoreCase);
    }
}