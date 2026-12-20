using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;

namespace Treadix.Security.Licensing;

public sealed record LicenseActivateRequest(
    [property: JsonPropertyName("licenseKey")] string LicenseKey,
    [property: JsonPropertyName("machineFingerprint")] string MachineFingerprint,
    [property: JsonPropertyName("hostname")] string Hostname,
    [property: JsonPropertyName("windowsVersion")] string WindowsVersion,
    [property: JsonPropertyName("cpu")] string? Cpu = null,
    [property: JsonPropertyName("ram")] string? Ram = null,
    [property: JsonPropertyName("motherboard")] string? Motherboard = null);

public sealed record LicenseServerResponse(
    [property: JsonPropertyName("success")] bool Success,
    [property: JsonPropertyName("message")] string Message,
    [property: JsonPropertyName("licenseStatus")] string LicenseStatus,
    [property: JsonPropertyName("activationToken")] string? ActivationToken = null,
    [property: JsonPropertyName("expiresAt")] string? ExpiresAt = null,
    [property: JsonPropertyName("maxMachines")] int? MaxMachines = null,
    [property: JsonPropertyName("currentMachines")] int? CurrentMachines = null);

public interface IMachineFingerprintProvider
{
    string GetFingerprint();
    string GetHostname();
    string GetOsVersion();
}

public sealed class MachineFingerprintProvider : IMachineFingerprintProvider
{
    public string GetFingerprint()
    {
        var raw = $"{Environment.MachineName}|{Environment.ProcessorCount}|{Environment.OSVersion.Platform}|{Environment.UserDomainName}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexStringLower(hash);
    }

    public string GetHostname() => Environment.MachineName;
    public string GetOsVersion() => Environment.OSVersion.VersionString;
}

public interface ICloudLicenseClient
{
    Task<LicenseServerResponse> ActivateAsync(string licenseKey, CancellationToken ct = default);
    Task<LicenseServerResponse> ValidateAsync(string activationToken, CancellationToken ct = default);
    Task<bool> SendHeartbeatAsync(string activationToken, CancellationToken ct = default);
}

public sealed class CloudLicenseClient : ICloudLicenseClient
{
    private readonly HttpClient _http;
    private readonly IMachineFingerprintProvider _fingerprintProvider;
    private readonly ILogger<CloudLicenseClient> _logger;

    public CloudLicenseClient(
        HttpClient http,
        IMachineFingerprintProvider fingerprintProvider,
        ILogger<CloudLicenseClient> logger)
    {
        _http = http;
        _fingerprintProvider = fingerprintProvider;
        _logger = logger;
    }

    public async Task<LicenseServerResponse> ActivateAsync(string licenseKey, CancellationToken ct = default)
    {
        var req = new LicenseActivateRequest(
            licenseKey.Trim(),
            _fingerprintProvider.GetFingerprint(),
            _fingerprintProvider.GetHostname(),
            _fingerprintProvider.GetOsVersion());

        try
        {
            using var resp = await _http.PostAsJsonAsync("/api/license/activate", req, ct);
            var body = await resp.Content.ReadFromJsonAsync<LicenseServerResponse>(ct);
            return body ?? new LicenseServerResponse(false, "Sunucudan geçersiz yanıt alındı.", "UNKNOWN");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cloud license activation request failed.");
            return new LicenseServerResponse(false, $"Lisans sunucusuna ulaşılamadı: {ex.Message}", "OFFLINE");
        }
    }

    public async Task<LicenseServerResponse> ValidateAsync(string activationToken, CancellationToken ct = default)
    {
        try
        {
            using var resp = await _http.PostAsJsonAsync(
                "/api/license/validate",
                new { activationToken, machineFingerprint = _fingerprintProvider.GetFingerprint() },
                ct);
            var body = await resp.Content.ReadFromJsonAsync<LicenseServerResponse>(ct);
            return body ?? new LicenseServerResponse(false, "Doğrulama yanıtı okunamadı.", "UNKNOWN");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cloud license validation failed.");
            return new LicenseServerResponse(false, ex.Message, "OFFLINE");
        }
    }

    public async Task<bool> SendHeartbeatAsync(string activationToken, CancellationToken ct = default)
    {
        try
        {
            using var resp = await _http.PostAsJsonAsync(
                "/api/license/heartbeat",
                new
                {
                    activationToken,
                    machineFingerprint = _fingerprintProvider.GetFingerprint(),
                    hostname = _fingerprintProvider.GetHostname()
                },
                ct);
            return resp.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "License heartbeat skipped (network unavailable).");
            return false;
        }
    }
}
