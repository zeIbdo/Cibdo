using Cibdo.Application.Users.MakeAdmin;

using Mediator;

using Microsoft.Extensions.DependencyInjection;

namespace Cibdo.IntegrationTests.Infrastructure;

public static class TestAdmins
{
    public static async Task<TestUser> CreateAndLoginAsync(ApiFixture api, HttpClient client, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);

        var user = await TestUsers.RegisterAsync(client, cancellationToken);

        await using (var scope = api.Factory.Services.CreateAsyncScope())
        {
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            var result = await sender.Send(new MakeAdminCommand(user.Username), cancellationToken);
            Assert.True(result.IsSuccess);
        }

        var session = await TestUsers.LoginAsync(client, user, cancellationToken);
        AuthApi.UseAccessToken(client, session.AccessToken);
        return user;
    }
}
