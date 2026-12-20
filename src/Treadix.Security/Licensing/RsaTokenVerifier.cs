using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Treadix.Security.Licensing;

public sealed record ActivationTokenPayload(
    [property: JsonPropertyName("licenseId")] string LicenseId,
    [property: JsonPropertyName("machineId")] string MachineId,
    [property: JsonPropertyName("fingerprint")] string Fingerprint,
    [property: JsonPropertyName("expiry")] string? Expiry,
    [property: JsonPropertyName("providerLicenseId")] string? ProviderLicenseId,
    [property: JsonPropertyName("issuedAt")] string IssuedAt);

public sealed record TokenVerificationResult(
    bool Valid,
    ActivationTokenPayload? Payload = null,
    string? Error = null);

/// <summary>
/// Verifies RSA-2048 SHA-256 signed activation tokens matching the Cihanak1/Treadix cloud server (lib/rsa.ts):
/// format: &lt;base64url(utf8 json)&gt;.&lt;base64url(rsa-sha256 signature over base64url payload)&gt;.
/// </summary>
public sealed class RsaTokenVerifier
{
    public TokenVerificationResult Verify(string token, string publicKeyPem, string? expectedFingerprint = null)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return new TokenVerificationResult(false, Error: "Lisans token'ı boş.");
        }

        if (string.IsNullOrWhiteSpace(publicKeyPem))
        {
            return new TokenVerificationResult(false, Error: "RSA doğrulama genel anahtarı (Public Key) yapılandırılmamış.");
        }

        var parts = token.Split('.');
        if (parts.Length != 2)
        {
            return new TokenVerificationResult(false, Error: "Geçersiz aktivasyon token formatı.");
        }

        try
        {
            var payloadBase64Url = parts[0];
            var signatureBytes = Base64UrlDecode(parts[1]);
            var signedData = Encoding.UTF8.GetBytes(payloadBase64Url);

            using var rsa = RSA.Create();
            rsa.ImportFromPem(publicKeyPem);

            var isSignatureValid = rsa.VerifyData(
                signedData,
                signatureBytes,
                HashAlgorithmName.SHA256,
                RSASignaturePadding.Pkcs1);

            if (!isSignatureValid)
            {
                return new TokenVerificationResult(false, Error: "RSA-2048 imza doğrulaması başarısız.");
            }

            var payloadJson = Encoding.UTF8.GetString(Base64UrlDecode(payloadBase64Url));
            var payload = JsonSerializer.Deserialize<ActivationTokenPayload>(payloadJson);
            if (payload is null)
            {
                return new TokenVerificationResult(false, Error: "Token içeriği çözümlenemedi.");
            }

            if (!string.IsNullOrWhiteSpace(expectedFingerprint) &&
                !string.Equals(payload.Fingerprint, expectedFingerprint, StringComparison.Ordinal))
            {
                return new TokenVerificationResult(false, Error: "Makine parmak izi uyuşmuyor.");
            }

            if (!string.IsNullOrWhiteSpace(payload.Expiry) &&
                DateTimeOffset.TryParse(payload.Expiry, out var expiryDate) &&
                expiryDate < DateTimeOffset.UtcNow)
            {
                return new TokenVerificationResult(false, payload, "Lisans süresi dolmuş.");
            }

            return new TokenVerificationResult(true, payload);
        }
        catch (Exception ex)
        {
            return new TokenVerificationResult(false, Error: $"Token doğrulama hatası: {ex.Message}");
        }
    }

    public static string SignForTesting(ActivationTokenPayload payload, string privateKeyPem)
    {
        var json = JsonSerializer.Serialize(payload);
        var payloadB64 = Base64UrlEncode(Encoding.UTF8.GetBytes(json));

        using var rsa = RSA.Create();
        rsa.ImportFromPem(privateKeyPem);
        var sig = rsa.SignData(Encoding.UTF8.GetBytes(payloadB64), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return $"{payloadB64}.{Base64UrlEncode(sig)}";
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string input)
    {
        var s = input.Replace('-', '+').Replace('_', '/');
        switch (s.Length % 4)
        {
            case 2: s += "=="; break;
            case 3: s += "="; break;
        }
        return Convert.FromBase64String(s);
    }
}
