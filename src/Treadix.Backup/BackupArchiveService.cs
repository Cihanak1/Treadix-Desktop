using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Treadix.Backup;

public sealed record BackupManifest(
    string FormatVersion,
    DateTimeOffset CreatedUtc,
    string DatabaseEngine,
    string SqlSha256,
    bool Encrypted);

public sealed record BackupVerificationResult(bool Valid, BackupManifest? Manifest = null, string? Error = null);

/// <summary>
/// Creates and verifies authenticated .treadixbak v2 archives (ZIP + manifest.json + SHA-256 + optional AES-256-GCM).
/// </summary>
public sealed class BackupArchiveService
{
    private const string SqlEntryName = "database.sql";
    private const string EncryptedEntryName = "database.sql.enc";
    private const string ManifestEntryName = "manifest.json";

    public async Task<BackupManifest> CreateArchiveAsync(
        string sqlContent,
        string outputArchivePath,
        string? encryptionPassphrase = null,
        string databaseEngine = "postgresql",
        CancellationToken ct = default)
    {
        var sqlBytes = Encoding.UTF8.GetBytes(sqlContent);
        var sha256 = Convert.ToHexStringLower(SHA256.HashData(sqlBytes));
        var isEncrypted = !string.IsNullOrEmpty(encryptionPassphrase);

        var manifest = new BackupManifest("2.0", DateTimeOffset.UtcNow, databaseEngine, sha256, isEncrypted);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputArchivePath))!);

        await using var fs = new FileStream(outputArchivePath, FileMode.Create, FileAccess.Write, FileShare.None);
        using var zip = new ZipArchive(fs, ZipArchiveMode.Create);

        var manifestEntry = zip.CreateEntry(ManifestEntryName, CompressionLevel.Optimal);
        await using (var ms = manifestEntry.Open())
        {
            await JsonSerializer.SerializeAsync(ms, manifest, cancellationToken: ct);
        }

        if (isEncrypted)
        {
            var payload = EncryptAesGcm(sqlBytes, encryptionPassphrase!);
            var encEntry = zip.CreateEntry(EncryptedEntryName, CompressionLevel.NoCompression);
            await using var es = encEntry.Open();
            await es.WriteAsync(payload, ct);
        }
        else
        {
            var sqlEntry = zip.CreateEntry(SqlEntryName, CompressionLevel.Optimal);
            await using var ss = sqlEntry.Open();
            await ss.WriteAsync(sqlBytes, ct);
        }

        return manifest;
    }

    public async Task<(BackupVerificationResult Verification, string? SqlContent)> ExtractAndVerifyAsync(
        string archivePath,
        string? encryptionPassphrase = null,
        CancellationToken ct = default)
    {
        if (!File.Exists(archivePath))
        {
            return (new BackupVerificationResult(false, Error: "Yedek dosyası bulunamadı."), null);
        }

        if (archivePath.EndsWith(".sql", StringComparison.OrdinalIgnoreCase))
        {
            var plain = await File.ReadAllTextAsync(archivePath, Encoding.UTF8, ct);
            var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(plain)));
            return (new BackupVerificationResult(true, new BackupManifest("plain-sql", File.GetLastWriteTimeUtc(archivePath), "sql", hash, false)), plain);
        }

        try
        {
            using var zip = ZipFile.OpenRead(archivePath);
            var manifestEntry = zip.GetEntry(ManifestEntryName);
            if (manifestEntry is null)
            {
                return (new BackupVerificationResult(false, Error: "Arşiv içinde manifest.json bulunamadı."), null);
            }

            BackupManifest? manifest;
            await using (var ms = manifestEntry.Open())
            {
                manifest = await JsonSerializer.DeserializeAsync<BackupManifest>(ms, cancellationToken: ct);
            }

            if (manifest is null)
            {
                return (new BackupVerificationResult(false, Error: "Manifest okunamadı."), null);
            }

            byte[] sqlBytes;
            if (manifest.Encrypted)
            {
                if (string.IsNullOrEmpty(encryptionPassphrase))
                {
                    return (new BackupVerificationResult(false, manifest, "Şifreli yedek için parola gereklidir."), null);
                }

                var encEntry = zip.GetEntry(EncryptedEntryName)
                    ?? throw new InvalidDataException("Şifreli veri bloğu eksik.");
                using var ems = new MemoryStream();
                await using (var es = encEntry.Open()) { await es.CopyToAsync(ems, ct); }
                sqlBytes = DecryptAesGcm(ems.ToArray(), encryptionPassphrase);
            }
            else
            {
                var sqlEntry = zip.GetEntry(SqlEntryName)
                    ?? throw new InvalidDataException("database.sql girdisi eksik.");
                using var sms = new MemoryStream();
                await using (var ss = sqlEntry.Open()) { await ss.CopyToAsync(sms, ct); }
                sqlBytes = sms.ToArray();
            }

            var actualHash = Convert.ToHexStringLower(SHA256.HashData(sqlBytes));
            if (!CryptographicOperations.FixedTimeEquals(
                    Encoding.ASCII.GetBytes(actualHash),
                    Encoding.ASCII.GetBytes(manifest.SqlSha256.ToLowerInvariant())))
            {
                return (new BackupVerificationResult(false, manifest, "SHA-256 bütünlük doğrulaması başarısız! Dosya bozulmuş veya değiştirilmiş."), null);
            }

            return (new BackupVerificationResult(true, manifest), Encoding.UTF8.GetString(sqlBytes));
        }
        catch (CryptographicException)
        {
            return (new BackupVerificationResult(false, Error: "Yedek parolası hatalı veya şifreli veri kurcalanmış."), null);
        }
        catch (Exception ex)
        {
            return (new BackupVerificationResult(false, Error: $"Arşiv doğrulama hatası: {ex.Message}"), null);
        }
    }

    private static byte[] EncryptAesGcm(byte[] plaintext, string passphrase)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var nonce = RandomNumberGenerator.GetBytes(12);
        var key = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(passphrase), salt, 100_000, HashAlgorithmName.SHA256, 32);
        var ciphertext = new byte[plaintext.Length];
        var tag = new byte[16];

        using var aes = new AesGcm(key, 16);
        aes.Encrypt(nonce, plaintext, ciphertext, tag);

        var output = new byte[16 + 12 + 16 + ciphertext.Length];
        Buffer.BlockCopy(salt, 0, output, 0, 16);
        Buffer.BlockCopy(nonce, 0, output, 16, 12);
        Buffer.BlockCopy(tag, 0, output, 28, 16);
        Buffer.BlockCopy(ciphertext, 0, output, 44, ciphertext.Length);
        return output;
    }

    private static byte[] DecryptAesGcm(byte[] blob, string passphrase)
    {
        if (blob.Length < 44) throw new CryptographicException("Truncated encrypted payload.");

        var salt = blob[..16];
        var nonce = blob[16..28];
        var tag = blob[28..44];
        var ciphertext = blob[44..];
        var key = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(passphrase), salt, 100_000, HashAlgorithmName.SHA256, 32);
        var plaintext = new byte[ciphertext.Length];

        using var aes = new AesGcm(key, 16);
        aes.Decrypt(nonce, ciphertext, tag, plaintext);
        return plaintext;
    }
}
