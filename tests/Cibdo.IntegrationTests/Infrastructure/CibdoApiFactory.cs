using Cibdo.Application.Abstractions.Authentication;
using Cibdo.Application.Abstractions.Payments;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Cibdo.IntegrationTests.Infrastructure;

public sealed class CibdoApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;
    private readonly TimeProvider? _timeProvider;

    public CibdoApiFactory(string connectionString, TimeProvider? timeProvider = null)
    {
        _connectionString = connectionString;
        _timeProvider = timeProvider;
    }

    public FakePaymentProvider PaymentProvider { get; } = new();

    public HttpClient CreateApiClient()
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = false
        });

        client.DefaultRequestHeaders.Add(TestClientIpStartupFilter.HeaderName, TestClientIpStartupFilter.NewRandomIp());
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IPwnedPasswordChecker>();
            services.AddSingleton<IPwnedPasswordChecker, FakePwnedPasswordChecker>();
            services.AddSingleton<IStartupFilter, TestClientIpStartupFilter>();
            services.RemoveAll<IPaymentProvider>();
            services.AddSingleton<IPaymentProvider>(PaymentProvider);

            if (_timeProvider is not null)
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton(_timeProvider);
            }
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ConfigureHostConfiguration(configuration => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = _connectionString,
            ["Jwt:Keys:0:Id"] = TestSigningKey.Id,
            ["Jwt:Keys:0:PrivateKey"] = TestSigningKey.PrivateKey,
            ["PaymentProvider:WebhookSecret"] = TestWebhookSecret.Value,
            ["PaymentProvider:WebhookUrl"] = "https://localhost/api/webhooks/payment-provider"
        }));

        return base.CreateHost(builder);
    }
}
