using System.Net;
using System.Net.Http.Json;

using Cibdo.IntegrationTests.Infrastructure;

namespace Cibdo.IntegrationTests.Transfers;

public sealed class TransferRaceTests
{
    private const string Azn = "AZN";

    private readonly ApiFixture _api;

    public TransferRaceTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task Transfer_TwentyAtOnceWithMoneyForTen_ExactlyTenSucceed()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var senderClient = _api.Factory.CreateApiClient();
        using var recipientClient = _api.Factory.CreateApiClient();
        var sender = await TestUsers.RegisterAndLoginAsync(senderClient, cancellationToken);
        var recipient = await TestUsers.RegisterAndLoginAsync(recipientClient, cancellationToken);
        await TestDatabase.DepositAsync(_api, sender.Id, Azn, 1_000, cancellationToken);

        var statusCodes = await SendAllAtOnceAsync(Enumerable.Range(0, 20)
            .Select(_ => TransferApi.SendAsync(senderClient, recipient.Username, Azn, 100, cancellationToken)));

        Assert.Equal(10, statusCodes.Count(statusCode => statusCode == HttpStatusCode.Created));
        Assert.Equal(10, statusCodes.Count(statusCode => statusCode == HttpStatusCode.Conflict));
        Assert.Equal(0L, await TransferApi.GetBalanceAsync(senderClient, Azn, cancellationToken));
        Assert.Equal(1_000L, await TransferApi.GetBalanceAsync(recipientClient, Azn, cancellationToken));
    }

    [Fact]
    public async Task Transfer_BothDirectionsAtOnce_AllSucceedWithoutDeadlock()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var aliClient = _api.Factory.CreateApiClient();
        using var valiClient = _api.Factory.CreateApiClient();
        var ali = await TestUsers.RegisterAndLoginAsync(aliClient, cancellationToken);
        var vali = await TestUsers.RegisterAndLoginAsync(valiClient, cancellationToken);
        await TestDatabase.DepositAsync(_api, ali.Id, Azn, 1_000, cancellationToken);
        await TestDatabase.DepositAsync(_api, vali.Id, Azn, 1_000, cancellationToken);

        var statusCodes = await SendAllAtOnceAsync(Enumerable.Range(0, 10).SelectMany(_ => new[]
        {
            TransferApi.SendAsync(aliClient, vali.Username, Azn, 100, cancellationToken),
            TransferApi.SendAsync(valiClient, ali.Username, Azn, 100, cancellationToken)
        }));

        Assert.All(statusCodes, statusCode => Assert.Equal(HttpStatusCode.Created, statusCode));
        Assert.Equal(1_000L, await TransferApi.GetBalanceAsync(aliClient, Azn, cancellationToken));
        Assert.Equal(1_000L, await TransferApi.GetBalanceAsync(valiClient, Azn, cancellationToken));
    }

    [Fact]
    public async Task Transfer_SameKeyFiveTimesAtOnce_MovesMoneyOnce()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var sender = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);
        var recipient = await TestUsers.RegisterAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, sender.Id, Azn, 1_000, cancellationToken);
        var key = TransferApi.NewKey();

        var responses = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => TransferApi.SendAsync(client, recipient.Username, Azn, 100, key, cancellationToken)));
        try
        {
            Assert.All(responses, response => Assert.Equal(HttpStatusCode.Created, response.StatusCode));
            var transfers = await Task.WhenAll(responses.Select(response =>
                response.Content.ReadFromJsonAsync<TransferBody>(cancellationToken)));
            Assert.Single(transfers.Select(transfer => transfer?.Id).Distinct());
            Assert.Equal(4, responses.Count(response => response.Headers.Contains(TransferApi.IdempotentReplayedHeader)));
        }
        finally
        {
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }

        Assert.Equal(900L, await TransferApi.GetBalanceAsync(client, Azn, cancellationToken));
    }

    private static async Task<HttpStatusCode[]> SendAllAtOnceAsync(IEnumerable<Task<HttpResponseMessage>> requests)
    {
        var responses = await Task.WhenAll(requests);
        var statusCodes = responses.Select(response => response.StatusCode).ToArray();

        foreach (var response in responses)
        {
            response.Dispose();
        }

        return statusCodes;
    }
}
