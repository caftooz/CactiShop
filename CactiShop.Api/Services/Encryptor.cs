using System.Security.Cryptography;
using System.Text;

namespace CactiShop.Api.Services;

public static class Encryptor
{
    private const string Prefix = "pbkdf2-sha256-v1$";

    public static (string Hash, string Salt) HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(32);
        return (Prefix + Convert.ToBase64String(Derive(password, salt)), Convert.ToBase64String(salt));
    }

    public static bool NeedsUpgrade(string hash) => !hash.StartsWith(Prefix, StringComparison.Ordinal);

    public static bool Verify(string password, string hash, string salt)
    {
        var bytes = Convert.FromBase64String(salt);
        // Keep pre-migration accounts usable until their next successful login.
        if (NeedsUpgrade(hash))
            return CryptographicOperations.FixedTimeEquals(
                SHA256.HashData(Encoding.UTF8.GetBytes(password).Concat(bytes).ToArray()),
                Convert.FromBase64String(hash));
        return CryptographicOperations.FixedTimeEquals(Derive(password, bytes), Convert.FromBase64String(hash[Prefix.Length..]));
    }

    private static byte[] Derive(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, 600_000, HashAlgorithmName.SHA256, 32);
}
