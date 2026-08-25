using System.Security.Cryptography;

namespace MyBank.Web.Services;

public sealed class PasswordHasher
{
    private const int Iterations = 120_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public (string Hash, string Salt) Hash(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            HashSize);

        return (Convert.ToBase64String(hash), Convert.ToBase64String(salt));
    }

    public bool Verify(string password, string encodedHash, string encodedSalt)
    {
        try
        {
            byte[] expectedHash = Convert.FromBase64String(encodedHash);
            byte[] salt = Convert.FromBase64String(encodedSalt);
            byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                Iterations,
                HashAlgorithmName.SHA256,
                HashSize);

            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}

public static class NumberGenerator
{
    public static string Numeric(int length, string prefix = "")
    {
        char[] value = new char[length];

        for (int index = 0; index < prefix.Length; index++)
        {
            value[index] = prefix[index];
        }

        for (int index = prefix.Length; index < length; index++)
        {
            value[index] = (char)('0' + RandomNumberGenerator.GetInt32(10));
        }

        return new string(value);
    }

    public static string Reference() =>
        $"MB-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..23].ToUpperInvariant();
}
