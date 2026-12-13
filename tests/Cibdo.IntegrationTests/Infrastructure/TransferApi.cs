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

    public static async Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        string recipient,
        string currency,
        long amount,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/transfers")
        {
            Content = JsonContent.Create(new { recipient, currency, amount })
        };

        if (idempotencyKey is not null)
        {
            request.Headers.Add(IdempotencyKeyHeader, idempotencyKey);
        }

        return await client.SendAsync(request, cancellationToken);
    }

    public static string NewKey() => Guid.NewGuid().ToString();

    public static async Task<long?> GetBalanceAsync(HttpClient client, string currency, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);

        var wallet = await client.GetFromJsonAsync<WalletBody>("/api/wallets/me", cancellationToken)
            ?? throw new InvalidOperationException("The wallet response has no body.");

        return wallet.Accounts.SingleOrDefault(account => account.Currency == currency)?.Balance;
    }
}
