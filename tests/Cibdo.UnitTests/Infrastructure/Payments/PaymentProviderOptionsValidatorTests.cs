using System.Security.Cryptography;

using Cibdo.Infrastructure.Payments;

namespace Cibdo.UnitTests.Infrastructure.Payments;

public class PaymentProviderOptionsValidatorTests
{
    private static readonly Uri WebhookUrl = new("https://localhost/api/webhooks/payment-provider");

    private static PaymentProviderOptions Options(string secret, Uri? webhookUrl) =>
        new() { WebhookSecret = secret, WebhookUrl = webhookUrl };

    [Fact]
    public void Validate_ValidOptions_Succeeds()
    {
        var options = Options($"whsec_{Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))}", WebhookUrl);

        var result = new PaymentProviderOptionsValidator().Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData("")]
    [InlineData("secret")]
    [InlineData("whsec_not base64")]
    [InlineData("whsec_AAAAAAAAAAAAAAAA")]
    public void Validate_InvalidSecret_Fails(string secret)
    {
        var result = new PaymentProviderOptionsValidator().Validate(null, Options(secret, WebhookUrl));

        Assert.True(result.Failed);
    }

    [Fact]
    public void Validate_RelativeWebhookUrl_Fails()
    {
        var options = Options($"whsec_{Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))}", new Uri("/api/webhooks", UriKind.Relative));

        var result = new PaymentProviderOptionsValidator().Validate(null, options);

        Assert.True(result.Failed);
    }
}
