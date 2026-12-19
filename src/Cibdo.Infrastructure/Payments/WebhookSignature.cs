using System.Security.Cryptography;
using System.Text;

namespace Cibdo.Infrastructure.Payments;

public static class WebhookSignature
{
    public const string SecretPrefix = "whsec_";
    public const string Version = "v1";
    public const int MinimumSecretLength = 24;

    public static bool TryDecodeSecret(string? secret, out byte[] key)
    {
        key = [];
        if (string.IsNullOrEmpty(secret) || !secret.StartsWith(SecretPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        var buffer = new byte[secret.Length];
        if (!Convert.TryFromBase64String(secret[SecretPrefix.Length..], buffer, out var written) || written < MinimumSecretLength)
        {
            return false;
        }

        key = buffer[..written];
        return true;
    }

    public static byte[] Compute(byte[] key, string webhookId, string timestamp, string body)
    {
        var webhookText = $"{webhookId}.{timestamp}.{body}";
        var webhookBytes = Encoding.UTF8.GetBytes(webhookText);
        return HMACSHA256.HashData(key, webhookBytes);
    }

    public static string Sign(byte[] key, string webhookId, string timestamp, string body) =>
        $"{Version},{Convert.ToBase64String(Compute(key, webhookId, timestamp, body))}";
}
