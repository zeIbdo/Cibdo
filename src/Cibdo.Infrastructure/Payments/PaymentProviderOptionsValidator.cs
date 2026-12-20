using Microsoft.Extensions.Options;

namespace Cibdo.Infrastructure.Payments;

public sealed class PaymentProviderOptionsValidator : IValidateOptions<PaymentProviderOptions>
{
    public ValidateOptionsResult Validate(string? name, PaymentProviderOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var failures = new List<string>();

        if (!WebhookSignature.TryDecodeSecret(options.WebhookSecret, out _))
        {
            failures.Add(
                "PaymentProvider:WebhookSecret must be 'whsec_' followed by at least 24 random bytes in base64. " +
                "Set it with: dotnet user-secrets set \"PaymentProvider:WebhookSecret\" \"whsec_...\" --project src/Cibdo.Api");
        }

        if (options.WebhookUrl is not { IsAbsoluteUri: true })
        {
            failures.Add("PaymentProvider:WebhookUrl must be an absolute URL of this API's webhook endpoint.");
        }

        if (options.SimulatedDelay < TimeSpan.Zero)
        {
            failures.Add("PaymentProvider:SimulatedDelay can't be negative.");
        }

        return failures.Count > 0 ? ValidateOptionsResult.Fail(failures) : ValidateOptionsResult.Success;
    }
}
