using Microsoft.Extensions.Options;

namespace Cibdo.Infrastructure.Payments;

public sealed class PaymentProviderOptionsValidator : IValidateOptions<PaymentProviderOptions>
{
    public ValidateOptionsResult Validate(string? name, PaymentProviderOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (!WebhookSignature.TryDecodeSecret(options.WebhookSecret, out _))
        {
            return ValidateOptionsResult.Fail(
                "PaymentProvider:WebhookSecret must be 'whsec_' followed by at least 24 random bytes in base64. " +
                "Set it with: dotnet user-secrets set \"PaymentProvider:WebhookSecret\" \"whsec_...\" --project src/Cibdo.Api");
        }

        return ValidateOptionsResult.Success;
    }
}
