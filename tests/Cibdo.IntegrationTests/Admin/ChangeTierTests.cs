using System.Net;
using System.Net.Http.Json;

using Cibdo.IntegrationTests.Infrastructure;

namespace Cibdo.IntegrationTests.Admin;

public sealed class ChangeTierTests
{
    private const string Azn = "AZN";

    private readonly ApiFixture _api;

    public ChangeTierTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task ChangeTier_ToVerified_RaisesTheLimitWithoutANewLogin()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var adminClient = _api.Factory.CreateApiClient();
        using var userClient = _api.Factory.CreateApiClient();
        await TestAdmins.CreateAndLoginAsync(_api, adminClient, cancellationToken);
        var recipient = await TestUsers.RegisterAsync(adminClient, cancellationToken);
        var user = await TestUsers.RegisterAndLoginAsync(userClient, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 1_000_000, cancellationToken);

        using var before = await TransferApi.SendAsync(userClient, recipient.Username, Azn, 300_000, cancellationToken);
        using var change = await ChangeTierAsync(adminClient, user.Id, "Verified", "Passport checked", cancellationToken);
        using var after = await TransferApi.SendAsync(userClient, recipient.Username, Azn, 300_000, cancellationToken);
        using var aboveVerified = await TransferApi.SendAsync(userClient, recipient.Username, Azn, 500_001, cancellationToken);

        await ProblemAssert.HasCodeAsync(before, HttpStatusCode.Conflict, "Transfer.AboveMaxPerTransfer", cancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);
        Assert.Equal(HttpStatusCode.Created, after.StatusCode);
        await ProblemAssert.HasCodeAsync(aboveVerified, HttpStatusCode.Conflict, "Transfer.AboveMaxPerTransfer", cancellationToken);
    }

    [Theory]
    [InlineData("Verified")]
    [InlineData("verified")]
    public async Task ChangeTier_NameInAnyCase_IsAuditedWithTheOldAndNewTier(string tier)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestAdmins.CreateAndLoginAsync(_api, client, cancellationToken);
        var user = await TestUsers.RegisterAsync(client, cancellationToken);

        using var change = await ChangeTierAsync(client, user.Id, tier, "Passport checked", cancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);
        var audit = await client.GetFromJsonAsync<AuditPageBody>($"/api/admin/users/{user.Id}/audit", cancellationToken);
        Assert.NotNull(audit);
        var entry = Assert.Single(audit.Items);
        Assert.Equal("TierChanged", entry.Action);
        Assert.Equal("Standard -> Verified", entry.Details);
        Assert.Equal("Passport checked", entry.Reason);
    }

    [Theory]
    [InlineData("Standard", HttpStatusCode.Conflict, "User.AlreadyInTier")]
    [InlineData("Platinum", HttpStatusCode.NotFound, "Tier.NotFound")]
    public async Task ChangeTier_SameOrUnknownTier_IsRefused(string tier, HttpStatusCode expectedStatus, string expectedCode)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestAdmins.CreateAndLoginAsync(_api, client, cancellationToken);
        var user = await TestUsers.RegisterAsync(client, cancellationToken);

        using var response = await ChangeTierAsync(client, user.Id, tier, "Check", cancellationToken);

        await ProblemAssert.HasCodeAsync(response, expectedStatus, expectedCode, cancellationToken);
    }

    [Fact]
    public async Task ChangeTier_WithoutReason_Returns400()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestAdmins.CreateAndLoginAsync(_api, client, cancellationToken);
        var user = await TestUsers.RegisterAsync(client, cancellationToken);

        using var response = await ChangeTierAsync(client, user.Id, "Verified", " ", cancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ChangeTier_NormalUser_Returns403()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);

        using var response = await ChangeTierAsync(client, user.Id, "Verified", "Please", cancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private static Task<HttpResponseMessage> ChangeTierAsync(
        HttpClient client,
        Guid userId,
        string tier,
        string reason,
        CancellationToken cancellationToken) =>
        client.PostAsJsonAsync($"/api/admin/users/{userId}/tier", new { tier, reason }, cancellationToken);
}
