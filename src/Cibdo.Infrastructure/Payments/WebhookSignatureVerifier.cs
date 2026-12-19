using System.Globalization;
using System.Security.Cryptography;

using Cibdo.Application.Abstractions.Webhooks;

using Microsoft.Extensions.Options;

namespace Cibdo.Infrastructure.Payments;

public sealed class WebhookSignatureVerifier : IWebhookSignatureVerifier
{
    public static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(5);

    private const int SignatureLength = 32;
    private const string SignaturePrefix = WebhookSignature.Version + ",";

    private readonly byte[] _key;
    private readonly TimeProvider _timeProvider;

    public WebhookSignatureVerifier(IOptions<PaymentProviderOptions> options, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (!WebhookSignature.TryDecodeSecret(options.Value.WebhookSecret, out _key))
        {
            throw new InvalidOperationException("PaymentProvider:WebhookSecret is not a valid webhook secret.");
        }

        _timeProvider = timeProvider;
    }

    public bool IsValid(string? webhookId, string? timestamp, string? signature, string body)
    {
        ArgumentNullException.ThrowIfNull(body);

        if (string.IsNullOrEmpty(webhookId)
            || string.IsNullOrEmpty(signature)
            || !long.TryParse(timestamp, NumberStyles.None, CultureInfo.InvariantCulture, out var sentAtSeconds))
        {
            return false;
        }

        var nowSeconds = _timeProvider.GetUtcNow().ToUnixTimeSeconds();
        if (Math.Abs(nowSeconds - sentAtSeconds) > (long)Tolerance.TotalSeconds)
        {
            return false;
        }

        var expected = WebhookSignature.Compute(_key, webhookId, timestamp, body);
        return ContainsMatchingSignature(signature, expected);
    }

    private static bool ContainsMatchingSignature(string signatureHeader, byte[] expected)
    {
        var provided = new byte[SignatureLength];

        foreach (var candidate in signatureHeader.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (!candidate.StartsWith(SignaturePrefix, StringComparison.Ordinal))
            {
                continue;
            }

            if (!Convert.TryFromBase64String(candidate[SignaturePrefix.Length..], provided, out var written)
                || written != SignatureLength)
            {
                continue;
            }

            if (CryptographicOperations.FixedTimeEquals(provided, expected))
            {
                return true;
            }
        }

        return false;
    }
}
