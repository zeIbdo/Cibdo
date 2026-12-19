using System.Security.Cryptography;

using Cibdo.Infrastructure.Payments;

namespace Cibdo.UnitTests.Infrastructure.Payments;

public class PaymentProviderOptionsValidatorTests
{
    [Fact]
    public void Validate_ValidSecret_Succeeds()
    {
        var options = new PaymentProviderOptions { WebhookSecret = $"whsec_{Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))}" };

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
        var options = new PaymentProviderOptions { WebhookSecret = secret };

        var result = new PaymentProviderOptionsValidator().Validate(null, options);

        Assert.True(result.Failed);
    }
}
