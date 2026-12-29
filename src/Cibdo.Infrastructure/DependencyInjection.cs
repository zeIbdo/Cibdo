using Cibdo.Application.Abstractions.Authentication;
using Cibdo.Application.Abstractions.Data;
using Cibdo.Application.Abstractions.Payments;
using Cibdo.Application.Abstractions.Webhooks;
using Cibdo.Application.Audit;
using Cibdo.Application.Currencies;
using Cibdo.Application.Payments;
using Cibdo.Application.Transactions;
using Cibdo.Application.Users;
using Cibdo.Application.Wallets;
using Cibdo.Domain.Accounts;
using Cibdo.Domain.Audit;
using Cibdo.Domain.Currencies;
using Cibdo.Domain.Ledger;
using Cibdo.Domain.Payments;
using Cibdo.Domain.RefreshTokens;
using Cibdo.Domain.Tiers;
using Cibdo.Domain.Users;
using Cibdo.Domain.Wallets;
using Cibdo.Infrastructure.Authentication;
using Cibdo.Infrastructure.Payments;
using Cibdo.Infrastructure.Payments.Simulated;
using Cibdo.Infrastructure.Persistence;
using Cibdo.Infrastructure.Persistence.Interceptors;
using Cibdo.Infrastructure.Persistence.Queries;
using Cibdo.Infrastructure.Persistence.Repositories;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Cibdo.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException(
                "Connection string 'Default' is missing. Set it with: dotnet user-secrets set \"ConnectionStrings:Default\" \"...\" --project src/Cibdo.Api");

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<TimestampsInterceptor>();

        services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
            options
                .UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(serviceProvider.GetRequiredService<TimestampsInterceptor>()));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ApplicationDbContext>());

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IWalletRepository, WalletRepository>();
        services.AddScoped<ITierRepository, TierRepository>();
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<ICurrencyRepository, CurrencyRepository>();
        services.AddScoped<ILedgerTransactionRepository, LedgerTransactionRepository>();
        services.AddScoped<IPaymentOrderRepository, PaymentOrderRepository>();
        services.AddScoped<IWebhookInbox, WebhookInbox>();
        services.AddScoped<IAuditEntryRepository, AuditEntryRepository>();

        services.AddScoped<IUserQueries, UserQueries>();
        services.AddScoped<IAuditQueries, AuditQueries>();
        services.AddScoped<IWalletQueries, WalletQueries>();
        services.AddScoped<ICurrencyQueries, CurrencyQueries>();
        services.AddScoped<ITransactionQueries, TransactionQueries>();
        services.AddScoped<IPaymentQueries, PaymentQueries>();

        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddHttpClient<IPwnedPasswordChecker, HaveIBeenPwnedPasswordChecker>(client =>
        {
            client.BaseAddress = HaveIBeenPwnedPasswordChecker.BaseAddress;
            client.Timeout = HaveIBeenPwnedPasswordChecker.Timeout;
        });

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<JwtOptions>, JwtOptionsValidator>();
        services.AddSingleton<JwtSigningKeys>();
        services.AddSingleton<ITokenService, JwtTokenService>();

        services.AddOptions<PaymentProviderOptions>()
            .Bind(configuration.GetSection(PaymentProviderOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<PaymentProviderOptions>, PaymentProviderOptionsValidator>();
        services.AddSingleton<IWebhookSignatureVerifier, WebhookSignatureVerifier>();
        services.AddSingleton<SimulatedWebhookChannel>();
        services.AddSingleton<IPaymentProvider, SimulatedPaymentProvider>();
        services.AddHttpClient(SimulatedWebhookSender.HttpClientName);
        services.AddHostedService<SimulatedWebhookSender>();

        return services;
    }
}
