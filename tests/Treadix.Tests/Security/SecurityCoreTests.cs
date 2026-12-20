using System.Security.Cryptography;
using Treadix.Security;
using Treadix.Security.Licensing;
using Xunit;

namespace Treadix.Tests.Security;

public sealed class SecurityCoreTests
{
    [Fact]
    public void PasswordHasher_VerifiesLegacySchemaSqlAdminHash()
    {
        var hasher = new PasswordHasher();
        const string legacyHash = "7bb8c5501817d8542a84e13497c4b45832e768a9dc21383f8dd527f36c0b75d9";
        const string legacySalt = "00112233445566778899aabbccddeeff";

        Assert.True(hasher.Verify("admin", legacyHash, legacySalt));
        Assert.False(hasher.Verify("wrong", legacyHash, legacySalt));
        Assert.True(hasher.NeedsUpgrade(legacyHash));
    }

    [Fact]
    public void PasswordHasher_ModernV2Hash_VerifiesAndDoesNotNeedUpgrade()
    {
        var hasher = new PasswordHasher();
        var (hash, salt) = hasher.HashPassword("StrongP@ss2026!");

        Assert.StartsWith("v2$100000$", hash);
        Assert.True(hasher.Verify("StrongP@ss2026!", hash, salt));
        Assert.False(hasher.Verify("WrongPass", hash, salt));
        Assert.False(hasher.NeedsUpgrade(hash));
    }

    [Fact]
    public void RsaTokenVerifier_ValidatesSignedTokenAndRejectsTampering()
    {
        using var rsa = RSA.Create(2048);
        var pubPem = rsa.ExportSubjectPublicKeyInfoPem();
        var privPem = rsa.ExportPkcs8PrivateKeyPem();

        var payload = new ActivationTokenPayload(
            LicenseId: "lic-1",
            MachineId: "mach-1",
            Fingerprint: "fp-abc-123",
            Expiry: DateTimeOffset.UtcNow.AddDays(30).ToString("O"),
            ProviderLicenseId: null,
            IssuedAt: DateTimeOffset.UtcNow.ToString("O"));

        var token = RsaTokenVerifier.SignForTesting(payload, privPem);
        var verifier = new RsaTokenVerifier();

        var ok = verifier.Verify(token, pubPem, expectedFingerprint: "fp-abc-123");
        Assert.True(ok.Valid, ok.Error);
        Assert.Equal("lic-1", ok.Payload?.LicenseId);

        var wrongFp = verifier.Verify(token, pubPem, expectedFingerprint: "different-fp");
        Assert.False(wrongFp.Valid);

        var tampered = token[..^2] + "AA";
        Assert.False(verifier.Verify(tampered, pubPem).Valid);
    }
}
