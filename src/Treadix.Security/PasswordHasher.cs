using System.Security.Cryptography;
using System.Text;

namespace Treadix.Security;

public interface IPasswordHasher
{
    (string Hash, string Salt) HashPassword(string password);
    bool Verify(string password, string storedHash, string storedSalt);
    bool NeedsUpgrade(string storedHash);
}

/// <summary>
/// PBKDF2-HMAC-SHA256 password hasher.
/// Backward-compatible with verified legacy Treadix C++ schema.sql hashes
/// (10,000 iterations, 16-byte binary salt hex-encoded, 32-byte lowercase hex hash),
/// while issuing 100,000-iteration v2 hashes for all new/rotated passwords.
/// </summary>
public sealed class PasswordHasher : IPasswordHasher
{
    private const int LegacyIterations = 10_000;
    private const int ModernIterations = 100_000;
    private const int SaltSizeBytes = 16;
    private const int KeySizeBytes = 32;
    private const string V2Prefix = "v2$";

    public (string Hash, string Salt) HashPassword(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);

        var saltBytes = RandomNumberGenerator.GetBytes(SaltSizeBytes);
        var key = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password),
            saltBytes,
            ModernIterations,
            HashAlgorithmName.SHA256,
            KeySizeBytes);

        var saltHex = Convert.ToHexStringLower(saltBytes);
        var hash = $"{V2Prefix}{ModernIterations}${Convert.ToHexStringLower(key)}";
        return (hash, saltHex);
    }

    public bool Verify(string password, string storedHash, string storedSalt)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(storedHash) || string.IsNullOrEmpty(storedSalt))
        {
            return false;
        }

        byte[] saltBytes;
        try
        {
            saltBytes = Convert.FromHexString(storedSalt);
        }
        catch (FormatException)
        {
            return false;
        }

        int iterations;
        string expectedHex;

        if (storedHash.StartsWith(V2Prefix, StringComparison.Ordinal))
        {
            var parts = storedHash.Split('$');
            if (parts.Length != 3 || !int.TryParse(parts[1], out iterations) || iterations < LegacyIterations)
            {
                return false;
            }

            expectedHex = parts[2];
        }
        else
        {
            iterations = LegacyIterations;
            expectedHex = storedHash;
        }

        byte[] expectedBytes;
        try
        {
            expectedBytes = Convert.FromHexString(expectedHex);
        }
        catch (FormatException)
        {
            return false;
        }

        var actualBytes = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password),
            saltBytes,
            iterations,
            HashAlgorithmName.SHA256,
            expectedBytes.Length);

        return CryptographicOperations.FixedTimeEquals(actualBytes, expectedBytes);
    }

    public bool NeedsUpgrade(string storedHash) =>
        string.IsNullOrEmpty(storedHash) || !storedHash.StartsWith(V2Prefix, StringComparison.Ordinal);
}
