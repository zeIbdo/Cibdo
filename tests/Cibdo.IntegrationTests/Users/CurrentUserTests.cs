using System.Net;
using System.Net.Http.Json;

using Cibdo.IntegrationTests.Infrastructure;

namespace Cibdo.IntegrationTests.Users;

public sealed class CurrentUserTests
{
    private readonly ApiFixture _api;

    public CurrentUserTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task GetCurrentUser_LoggedIn_ReturnsOwnProfile()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);

        using var response = await client.GetAsync("/api/users/me", cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var me = await response.Content.ReadFromJsonAsync<CurrentUserBody>(cancellationToken);
        Assert.NotNull(me);
        Assert.Equal(user.Id, me.Id);
        Assert.Equal(user.Username, me.Username);
        Assert.Equal(user.Email, me.Email);
        Assert.Null(me.Phone);
        Assert.Equal("User", me.Role);
        Assert.Equal("Active", me.Status);
    }
}
