using LicenseKeyTool.Models;
using LicenseKeyTool.Utils;
using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace LicenseKeyTool.Crypto;

public static class LicenseCrypto
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public sealed record KeyPairPem(string PublicKeyPem, string PrivateKeyPem);

    public sealed record ValidationResult(bool SignatureValid, bool IsExpired, LicensePayload? Payload);

    public static KeyPairPem GenerateKeyPairPem()
    {
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        var publicDer = ecdsa.ExportSubjectPublicKeyInfo();
        var privateDer = ecdsa.ExportPkcs8PrivateKey();

        var publicPem = PemEncode("PUBLIC KEY", publicDer);
        var privatePem = PemEncode("PRIVATE KEY", privateDer);

        return new KeyPairPem(publicPem, privatePem);
    }

    public static string CreateSignedLicenseToken(LicensePayload payload, string privateKeyPem)
    {
        using var ecdsa = ECDsa.Create();
        ecdsa.ImportFromPem(privateKeyPem);

        var payloadJson = JsonSerializer.Serialize(payload, JsonOpts);
        var payloadBytes = Encoding.UTF8.GetBytes(payloadJson);

        var payloadPart = Utils.Base64Url.Encode(payloadBytes);

        var signedBytes = Encoding.UTF8.GetBytes(payloadPart);
        var signature = ecdsa.SignData(signedBytes, HashAlgorithmName.SHA256);
        var sigPart = Utils.Base64Url.Encode(signature);

        return $"{payloadPart}.{sigPart}";
    }

    public static ValidationResult ValidateLicenseToken(string token, string publicKeyPem)
    {
        var parts = token.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 2)
            throw new InvalidOperationException("Token format invalid. Expected: payload.signature");

        var payloadPart = parts[0];
        var sigPart = parts[1];

        var payloadBytes = Utils.Base64Url.Decode(payloadPart);
        var signatureBytes = Utils.Base64Url.Decode(sigPart);

        using var ecdsa = ECDsa.Create();
        ecdsa.ImportFromPem(publicKeyPem);

        var signedBytes = Encoding.UTF8.GetBytes(payloadPart);
        var ok = ecdsa.VerifyData(signedBytes, signatureBytes, HashAlgorithmName.SHA256);

        LicensePayload? payload = null;
        bool expired = true;

        try
        {
            var json = Encoding.UTF8.GetString(payloadBytes);
            payload = JsonSerializer.Deserialize<LicensePayload>(json, JsonOpts);
            if (payload is not null)
                expired = DateTime.UtcNow > payload.ExpiryUtc;
        }
        catch
        {
        }

        return new ValidationResult(ok, expired, payload);
    }

    private static string PemEncode(string label, byte[] der)
    {
        var b64 = Convert.ToBase64String(der);
        var sb = new StringBuilder();
        sb.AppendLine($"-----BEGIN {label}-----");
        for (int i = 0; i < b64.Length; i += 64)
            sb.AppendLine(b64.Substring(i, Math.Min(64, b64.Length - i)));
        sb.AppendLine($"-----END {label}-----");
        return sb.ToString();
    }
}
