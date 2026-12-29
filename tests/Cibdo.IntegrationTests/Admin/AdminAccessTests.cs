using System.Net;
using System.Net.Http.Json;

using Cibdo.IntegrationTests.Infrastructure;

namespace Cibdo.IntegrationTests.Admin;

public sealed class AdminAccessTests
{
    private const string Azn = "AZN";

    private readonly ApiFixture _api;

    public AdminAccessTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task FindUser_Admin_SeesTheUserAndTheirWallet()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestAdmins.CreateAndLoginAsync(_api, client, cancellationToken);
        var user = await TestUsers.RegisterAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 500, cancellationToken);

        var found = await client.GetFromJsonAsync<UserOverviewBody>($"/api/admin/users?login={user.Email}", cancellationToken);

        Assert.NotNull(found);
        Assert.Equal(user.Id, found.Id);
        Assert.Equal(user.Username, found.Username);
        Assert.Equal("User", found.Role);
        Assert.Equal("Standard", found.Tier);
        Assert.NotNull(found.Wallet);
        Assert.Equal(500L, Assert.Single(found.Wallet.Accounts).Balance);
    }

    [Fact]
    public async Task FindUser_UnknownLogin_Returns404()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestAdmins.CreateAndLoginAsync(_api, client, cancellationToken);

        using var response = await client.GetAsync($"/api/admin/users?login={TestUsers.NewUsername()}", cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.NotFound, "User.NotFound", cancellationToken);
    }

    [Fact]
    public async Task GetUserTransactions_Admin_SeesTheUsersHistory()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestAdmins.CreateAndLoginAsync(_api, client, cancellationToken);
        var user = await TestUsers.RegisterAsync(client, cancellationToken);
        await TestDatabase.DepositAsync(_api, user.Id, Azn, 500, cancellationToken);

        var page = await client.GetFromJsonAsync<TransactionPageBody>($"/api/admin/users/{user.Id}/transactions", cancellationToken);

        Assert.NotNull(page);
        Assert.Equal(500L, Assert.Single(page.Items).Amount);
    }

    [Fact]
    public async Task AdminEndpoint_NormalUser_Returns403()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);

        using var response = await client.GetAsync($"/api/admin/users?login={user.Username}", cancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AdminEndpoint_WithoutLogin_Returns401()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();

        using var response = await client.GetAsync("/api/admin/users?login=ali", cancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AdminEndpoint_RoleRemovedWhileTheTokenIsStillValid_Returns403()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var admin = await TestAdmins.CreateAndLoginAsync(_api, client, cancellationToken);
        using var before = await client.GetAsync($"/api/admin/users?login={admin.Username}", cancellationToken);

        await TestDatabase.RemoveAdminRoleAsync(_api, admin.Id, cancellationToken);
        using var after = await client.GetAsync($"/api/admin/users?login={admin.Username}", cancellationToken);

        Assert.Equal(HttpStatusCode.OK, before.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, after.StatusCode);
    }
}
