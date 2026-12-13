using System.Net;
using System.Net.Http.Json;

using Cibdo.IntegrationTests.Infrastructure;

namespace Cibdo.IntegrationTests.Authentication;

public sealed class RegisterTests
{
    private readonly ApiFixture _api;

    public RegisterTests(ApiFixture api)
    {
        _api = api;
    }

    [Fact]
    public async Task Register_NewUser_Returns201WithLocationOfTheUser()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var username = TestUsers.NewUsername();

        using var response = await RegisterAsync(client, username, $"{username}@example.com", TestUsers.Password, cancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<RegisterBody>(cancellationToken);
        Assert.NotNull(body);
        Assert.NotEqual(Guid.Empty, body.Id);
        Assert.Equal($"/api/users/{body.Id}", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Register_UsernameTakenInOtherLetterCase_Returns409()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var existing = await TestUsers.RegisterAsync(client, cancellationToken);

        using var response = await RegisterAsync(
            client,
            existing.Username.ToUpperInvariant(),
            $"other_{existing.Email}",
            TestUsers.Password,
            cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Conflict, "User.UsernameTaken", cancellationToken);
    }

    [Fact]
    public async Task Register_EmailTakenInOtherLetterCase_Returns409()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var existing = await TestUsers.RegisterAsync(client, cancellationToken);

        using var response = await RegisterAsync(
            client,
            TestUsers.NewUsername(),
            existing.Email.ToUpperInvariant(),
            TestUsers.Password,
            cancellationToken);

        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Conflict, "User.EmailTaken", cancellationToken);
    }

    [Fact]
    public async Task Register_BreachedPassword_Returns400WithBreachMessage()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = _api.Factory.CreateApiClient();
        var username = TestUsers.NewUsername();

        using var response = await RegisterAsync(
            client,
            username,
            $"{username}@example.com",
            FakePwnedPasswordChecker.PwnedPassword,
            cancellationToken);

        var problem = await ProblemAssert.HasCodeAsync(response, HttpStatusCode.BadRequest, "Validation.Failed", cancellationToken);
        Assert.NotNull(problem.Errors);
        Assert.Contains(FakePwnedPasswordChecker.PwnedMessage, problem.Errors.Values.SelectMany(messages => messages));
    }

    private static Task<HttpResponseMessage> RegisterAsync(
        HttpClient client,
        string username,
        string email,
        string password,
        CancellationToken cancellationToken) =>
        client.PostAsJsonAsync("/api/users/register", new { username, email, password }, cancellationToken);
}
