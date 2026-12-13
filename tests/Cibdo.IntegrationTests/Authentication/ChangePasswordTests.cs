using System.Net;

using Cibdo.IntegrationTests.Infrastructure;

namespace Cibdo.IntegrationTests.Authentication;

public sealed class ChangePasswordTests
{
    private const string NewPassword = "NewSecret456!";

    private readonly ApiFixture _api;

    public ChangePasswordTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task ChangePassword_Valid_EndsOldSessionsAndReturnsANewOne()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAsync(client, cancellationToken);
        var laptop = await TestUsers.LoginAsync(client, user, cancellationToken);
        var phone = await TestUsers.LoginAsync(client, user, cancellationToken);
        AuthApi.UseAccessToken(client, laptop.AccessToken);

        using var response = await AuthApi.ChangePasswordAsync(client, user.Password, NewPassword, cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var newSession = await AuthApi.ReadSessionAsync(response, cancellationToken);
        using var laptopRefresh = await AuthApi.RefreshAsync(client, laptop.RefreshToken, cancellationToken);
        using var phoneRefresh = await AuthApi.RefreshAsync(client, phone.RefreshToken, cancellationToken);
        using var newSessionRefresh = await AuthApi.RefreshAsync(client, newSession.RefreshToken, cancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, laptopRefresh.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, phoneRefresh.StatusCode);
        Assert.Equal(HttpStatusCode.OK, newSessionRefresh.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_Valid_OnlyTheNewPasswordCanLogIn()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);

        using var response = await AuthApi.ChangePasswordAsync(client, user.Password, NewPassword, cancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var oldPasswordLogin = await AuthApi.LoginAsync(client, user.Username, user.Password, cancellationToken);
        using var newPasswordLogin = await AuthApi.LoginAsync(client, user.Username, NewPassword, cancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, oldPasswordLogin.StatusCode);
        Assert.Equal(HttpStatusCode.OK, newPasswordLogin.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_WrongCurrentPassword_Returns400()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        await TestUsers.RegisterAndLoginAsync(client, cancellationToken);

        using var response = await AuthApi.ChangePasswordAsync(client, "Wrong123!", NewPassword, cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "Auth.InvalidCurrentPassword", cancellationToken);
    }

    [Fact]
    public async Task ChangePassword_BreachedNewPassword_Returns400WithBreachMessage()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var user = await TestUsers.RegisterAndLoginAsync(client, cancellationToken);

        using var response = await AuthApi.ChangePasswordAsync(
            client,
            user.Password,
            FakePwnedPasswordChecker.PwnedPassword,
            cancellationToken);

        var problem = await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "Validation.Failed", cancellationToken);
        Assert.NotNull(problem.Errors);
        Assert.Contains(FakePwnedPasswordChecker.PwnedMessage, problem.Errors.Values.SelectMany(messages => messages));
    }
}
