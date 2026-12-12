using System.Net;

using Cibdo.Infrastructure.Authentication;

using Microsoft.Extensions.Logging.Abstractions;

namespace Cibdo.UnitTests.Infrastructure.Authentication;

public sealed class HaveIBeenPwnedPasswordCheckerTests
{
    private const string PasswordSuffix = "1E4C9B93F3F0682250B6CF8331B7EE68FD8";

    [Fact]
    public async Task IsPwnedAsync_SuffixListedWithCount_ReturnsTrue()
    {
        using var handler = StubHandler.Returning($"0018A45C4D1DEF81644B54AB7F969B88D65:1\r\n{PasswordSuffix}:52256179\r\n");

        Assert.True(await IsPwnedAsync(handler));
    }

    [Fact]
    public async Task IsPwnedAsync_SuffixNotListed_ReturnsFalse()
    {
        using var handler = StubHandler.Returning("0018A45C4D1DEF81644B54AB7F969B88D65:1\r\n");

        Assert.False(await IsPwnedAsync(handler));
    }

    [Fact]
    public async Task IsPwnedAsync_PaddingEntryWithZeroCount_ReturnsFalse()
    {
        using var handler = StubHandler.Returning($"{PasswordSuffix}:0\r\n");

        Assert.False(await IsPwnedAsync(handler));
    }

    [Fact]
    public async Task IsPwnedAsync_SendsOnlyHashPrefixWithPaddingAndUserAgent()
    {
        using var handler = StubHandler.Returning(string.Empty);

        await IsPwnedAsync(handler);

        var request = Assert.IsType<HttpRequestMessage>(handler.LastRequest);
        Assert.Equal(new Uri("https://api.pwnedpasswords.com/range/5BAA6"), request.RequestUri);
        Assert.Equal("true", Assert.Single(request.Headers.GetValues("Add-Padding")));
        Assert.Contains("Cibdo", request.Headers.UserAgent.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task IsPwnedAsync_ServiceError_FailsOpen()
    {
        using var handler = new StubHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)));

        Assert.False(await IsPwnedAsync(handler));
    }

    [Fact]
    public async Task IsPwnedAsync_Timeout_FailsOpen()
    {
        using var handler = new StubHandler(_ => Task.FromException<HttpResponseMessage>(new TaskCanceledException()));

        Assert.False(await IsPwnedAsync(handler));
    }

    [Fact]
    public async Task IsPwnedAsync_CallerCancels_Throws()
    {
        using var handler = StubHandler.Returning(string.Empty);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => IsPwnedAsync(handler, cancellation.Token));
    }

    private static async Task<bool> IsPwnedAsync(StubHandler handler, CancellationToken cancellationToken = default)
    {
        using var client = new HttpClient(handler, disposeHandler: false) { BaseAddress = HaveIBeenPwnedPasswordChecker.BaseAddress };
        var checker = new HaveIBeenPwnedPasswordChecker(client, NullLogger<HaveIBeenPwnedPasswordChecker>.Instance);

        return await checker.IsPwnedAsync("password", cancellationToken);
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, Task<HttpResponseMessage>> _respond;

        public StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond)
        {
            _respond = respond;
        }

        public HttpRequestMessage? LastRequest { get; private set; }

        public static StubHandler Returning(string body) =>
            new(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) }));

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            LastRequest = request;
            return _respond(request);
        }
    }
}
