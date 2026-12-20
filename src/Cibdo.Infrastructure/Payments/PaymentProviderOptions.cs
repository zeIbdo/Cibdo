namespace Cibdo.Infrastructure.Payments;

public sealed class PaymentProviderOptions
{
    public const string SectionName = "PaymentProvider";

    public string WebhookSecret { get; init; } = string.Empty;

    public Uri? WebhookUrl { get; init; }

    public TimeSpan SimulatedDelay { get; init; } = TimeSpan.FromSeconds(3);
}
