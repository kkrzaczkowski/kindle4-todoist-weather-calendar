using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using KindleDashboard.Json;
using KindleDashboard.Models;

namespace KindleDashboard.Services;

internal static class GoogleJwt
{
    private const string TokenAudience = "https://oauth2.googleapis.com/token";
    private const string CalendarScope = "https://www.googleapis.com/auth/calendar.readonly";

    public static GoogleServiceAccountCredentials ParseCredentials(string json)
    {
        var credentials = JsonSerializer.Deserialize(json, SnakeCaseJsonContext.Default.GoogleServiceAccountCredentials)
            ?? throw new InvalidOperationException("Nieprawidłowy plik konta usługi Google.");

        if (string.IsNullOrWhiteSpace(credentials.ClientEmail) || string.IsNullOrWhiteSpace(credentials.PrivateKey))
        {
            throw new InvalidOperationException("Konto usługi Google nie zawiera client_email lub private_key.");
        }

        credentials.PrivateKey = credentials.PrivateKey.Replace("\\n", "\n", StringComparison.Ordinal);
        credentials.TokenUri ??= TokenAudience;
        return credentials;
    }

    public static string CreateAssertion(GoogleServiceAccountCredentials credentials, DateTimeOffset utcNow)
    {
        var issuedAt = utcNow.ToUnixTimeSeconds();
        var expiresAt = issuedAt + 3600;
        var headerJson = string.IsNullOrWhiteSpace(credentials.PrivateKeyId)
            ? """{"alg":"RS256","typ":"JWT"}"""
            : $"{{\"alg\":\"RS256\",\"typ\":\"JWT\",\"kid\":\"{EscapeJson(credentials.PrivateKeyId)}\"}}";
        var payloadJson =
            $"{{\"iss\":\"{EscapeJson(credentials.ClientEmail!)}\",\"scope\":\"{CalendarScope}\",\"aud\":\"{credentials.TokenUri ?? TokenAudience}\",\"iat\":{issuedAt},\"exp\":{expiresAt}}}";

        var unsigned = $"{Base64Url(Encoding.UTF8.GetBytes(headerJson))}.{Base64Url(Encoding.UTF8.GetBytes(payloadJson))}";
        using var rsa = RSA.Create();
        rsa.ImportFromPem(credentials.PrivateKey);
        var signature = rsa.SignData(Encoding.UTF8.GetBytes(unsigned), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return $"{unsigned}.{Base64Url(signature)}";
    }

    private static string EscapeJson(string value)
        => value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);

    private static string Base64Url(byte[] data)
        => Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
