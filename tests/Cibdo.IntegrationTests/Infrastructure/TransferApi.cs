using System.Net.Http.Json;

namespace Cibdo.IntegrationTests.Infrastructure;

public static class TransferApi
{
    public const string IdempotencyKeyHeader = "Idempotency-Key";
    public const string IdempotentReplayedHeader = "Idempotent-Replayed";

    public static Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        string recipient,
        string currency,
        long amount,
        CancellationToken cancellationToken) =>
        SendAsync(client, recipient, currency, amount, NewKey(), cancellationToken);

    public static Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        string recipient,
        string currency,
        long amount,
        string? idempotencyKey,
        CancellationToken cancellationToken) =>
        SendAsync(client, recipient, currency, amount, idempotencyKey, note: null, cancellationToken);

    public static async Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        string recipient,
        string currency,
        long amount,
        string? idempotencyKey,
        string? note,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/transfers")
        {
            Content = JsonContent.Create(new { recipient, currency, amount, note })
        };

        if (idempotencyKey is not null)
        {
            request.Headers.Add(IdempotencyKeyHeader, idempotencyKey);
        }

        return await client.SendAsync(request, cancellationToken);
    }

    public static string NewKey() => Guid.NewGuid().ToString();

    public static async Task<TransactionPageBody> GetHistoryAsync(HttpClient client, string queryString, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);

        var page = await client.GetFromJsonAsync<TransactionPageBody>($"/api/wallets/me/transactions{queryString}", cancellationToken);
        return page ?? throw new InvalidOperationException("The history response has no body.");
    }

    public static async Task<long?> GetBalanceAsync(HttpClient client, string currency, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);

        var wallet = await client.GetFromJsonAsync<WalletBody>("/api/wallets/me", cancellationToken)
            ?? throw new InvalidOperationException("The wallet response has no body.");

        return wallet.Accounts.SingleOrDefault(account => account.Currency == currency)?.Balance;
    }
}
