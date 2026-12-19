using System.Net;
using System.Net.Http.Json;

namespace Cibdo.IntegrationTests.Infrastructure;

public static class PaymentApi
{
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
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/deposits")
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

    public static async Task<PaymentBody> GetPaymentAsync(HttpClient client, Guid paymentOrderId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);

        return await client.GetFromJsonAsync<PaymentBody>($"/api/payments/{paymentOrderId}", cancellationToken)
            ?? throw new InvalidOperationException("The payment response has no body.");
    }
}
