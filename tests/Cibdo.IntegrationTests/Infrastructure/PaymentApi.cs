using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Cibdo.IntegrationTests.Infrastructure;

public sealed record WebhookDelivery(string WebhookId, string Timestamp, string Body, string Signature)
{
    public static WebhookDelivery Create(string body, byte[]? key = null, DateTimeOffset? sentAt = null)
    {
        var webhookId = $"msg_{Guid.NewGuid():N}";
        var timestamp = (sentAt ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        var hash = HMACSHA256.HashData(key ?? TestWebhookSecret.Key, Encoding.UTF8.GetBytes($"{webhookId}.{timestamp}.{body}"));

        return new WebhookDelivery(webhookId, timestamp, body, $"v1,{Convert.ToBase64String(hash)}");
    }
}

public static class PaymentApi
{
    public const string DepositSucceeded = "deposit.succeeded";
    public const string DepositFailed = "deposit.failed";
    public const string WithdrawalSucceeded = "withdrawal.succeeded";
    public const string WithdrawalFailed = "withdrawal.failed";
    public const string WebhookPath = "/api/webhooks/payment-provider";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static Task<HttpResponseMessage> RequestDepositAsync(
        HttpClient client,
        string currency,
        long amount,
        CancellationToken cancellationToken) =>
        RequestDepositAsync(client, currency, amount, TransferApi.NewKey(), cancellationToken);

    public static async Task<HttpResponseMessage> RequestDepositAsync(
        HttpClient client,
        string currency,
        long amount,
        string? idempotencyKey,
        CancellationToken cancellationToken) =>
        await PostAsync(client, "/api/deposits", currency, amount, idempotencyKey, cancellationToken);

    public static Task<HttpResponseMessage> RequestWithdrawalAsync(
        HttpClient client,
        string currency,
        long amount,
        CancellationToken cancellationToken) =>
        RequestWithdrawalAsync(client, currency, amount, TransferApi.NewKey(), cancellationToken);

    public static async Task<HttpResponseMessage> RequestWithdrawalAsync(
        HttpClient client,
        string currency,
        long amount,
        string? idempotencyKey,
        CancellationToken cancellationToken) =>
        await PostAsync(client, "/api/withdrawals", currency, amount, idempotencyKey, cancellationToken);

    private static async Task<HttpResponseMessage> PostAsync(
        HttpClient client,
        string path,
        string currency,
        long amount,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);

        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(new { currency, amount })
        };

        if (idempotencyKey is not null)
        {
            request.Headers.Add(TransferApi.IdempotencyKeyHeader, idempotencyKey);
        }

        return await client.SendAsync(request, cancellationToken);
    }

    public static async Task<PaymentBody> StartDepositAsync(HttpClient client, string currency, long amount, CancellationToken cancellationToken)
    {
        using var response = await RequestDepositAsync(client, currency, amount, cancellationToken);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        return await response.Content.ReadFromJsonAsync<PaymentBody>(cancellationToken)
            ?? throw new InvalidOperationException("The deposit response has no body.");
    }

    public static async Task<PaymentBody> StartWithdrawalAsync(HttpClient client, string currency, long amount, CancellationToken cancellationToken)
    {
        using var response = await RequestWithdrawalAsync(client, currency, amount, cancellationToken);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        return await response.Content.ReadFromJsonAsync<PaymentBody>(cancellationToken)
            ?? throw new InvalidOperationException("The withdrawal response has no body.");
    }

    public static async Task<PaymentBody> GetPaymentAsync(HttpClient client, Guid paymentOrderId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);

        return await client.GetFromJsonAsync<PaymentBody>($"/api/payments/{paymentOrderId}", cancellationToken)
            ?? throw new InvalidOperationException("The payment response has no body.");
    }

    public static string WebhookBody(string type, Guid paymentOrderId, string? providerReference, string? failureCode = null) =>
        JsonSerializer.Serialize(new { type, data = new { paymentOrderId, providerReference, failureCode } }, JsonOptions);

    public static string WebhookBody(string type, Guid paymentOrderId) =>
        WebhookBody(type, paymentOrderId, FakePaymentProvider.ReferenceFor(paymentOrderId));

    public static async Task<HttpResponseMessage> SendWebhookAsync(HttpClient client, WebhookDelivery delivery, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(delivery);

        using var request = new HttpRequestMessage(HttpMethod.Post, WebhookPath)
        {
            Content = new StringContent(delivery.Body, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("webhook-id", delivery.WebhookId);
        request.Headers.Add("webhook-timestamp", delivery.Timestamp);
        request.Headers.Add("webhook-signature", delivery.Signature);

        return await client.SendAsync(request, cancellationToken);
    }

    public static async Task ConfirmAsync(HttpClient client, string type, Guid paymentOrderId, CancellationToken cancellationToken)
    {
        using var response = await SendWebhookAsync(client, WebhookDelivery.Create(WebhookBody(type, paymentOrderId)), cancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
