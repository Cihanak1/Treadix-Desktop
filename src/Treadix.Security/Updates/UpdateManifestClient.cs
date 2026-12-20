using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;

namespace Treadix.Security.Updates;

public sealed record UpdateBinaryInfo(
    [property: JsonPropertyName("fileName")] string FileName,
    [property: JsonPropertyName("fileSize")] long FileSize,
    [property: JsonPropertyName("sha256")] string Sha256,
    [property: JsonPropertyName("downloadUrl")] string DownloadUrl);

public sealed record UpdateManifest(
    [property: JsonPropertyName("manifestVersion")] string ManifestVersion,
    [property: JsonPropertyName("productName")] string ProductName,
    [property: JsonPropertyName("version")] string Version,
    [property: JsonPropertyName("build")] int Build,
    [property: JsonPropertyName("releaseChannel")] string ReleaseChannel,
    [property: JsonPropertyName("downloadUrl")] string DownloadUrl,
    [property: JsonPropertyName("sha256")] string Sha256,
    [property: JsonPropertyName("releaseNotes")] string ReleaseNotes,
    [property: JsonPropertyName("critical")] bool Critical,
    [property: JsonPropertyName("mandatory")] bool Mandatory,
    [property: JsonPropertyName("binary")] UpdateBinaryInfo? Binary);

public interface IUpdateManifestClient
{
    Task<UpdateManifest?> CheckForUpdateAsync(string channel = "stable", CancellationToken ct = default);
    Task<bool> VerifyFileSha256Async(string filePath, string expectedSha256, CancellationToken ct = default);
}

public sealed class UpdateManifestClient : IUpdateManifestClient
{
    private readonly HttpClient _http;
    private readonly ILogger<UpdateManifestClient> _logger;

    public UpdateManifestClient(HttpClient http, ILogger<UpdateManifestClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<UpdateManifest?> CheckForUpdateAsync(string channel = "stable", CancellationToken ct = default)
    {
        try
        {
            return await _http.GetFromJsonAsync<UpdateManifest>($"/api/update/manifest?channel={Uri.EscapeDataString(channel)}", ct);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Update manifest check failed.");
            return null;
        }
    }

    public async Task<bool> VerifyFileSha256Async(string filePath, string expectedSha256, CancellationToken ct = default)
    {
        if (!File.Exists(filePath) || string.IsNullOrWhiteSpace(expectedSha256))
        {
            return false;
        }

        await using var stream = File.OpenRead(filePath);
        var hashBytes = await SHA256.HashDataAsync(stream, ct);
        var actualHex = Convert.ToHexStringLower(hashBytes);
        return CryptographicOperations.FixedTimeEquals(
            System.Text.Encoding.ASCII.GetBytes(actualHex),
            System.Text.Encoding.ASCII.GetBytes(expectedSha256.Trim().ToLowerInvariant()));
    }
}
