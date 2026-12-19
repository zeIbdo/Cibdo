using System.Globalization;
using System.Security.Cryptography;

using Cibdo.Infrastructure.Payments;

using Microsoft.Extensions.Options;

namespace Cibdo.UnitTests.Infrastructure.Payments;

public class WebhookSignatureVerifierTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);
    private static readonly byte[] Key = RandomNumberGenerator.GetBytes(32);
    private const string WebhookId = "msg_1";
    private const string Body = "{\"type\":\"deposit.succeeded\"}";

    private static WebhookSignatureVerifier CreateVerifier() =>
        new(
            Options.Create(new PaymentProviderOptions { WebhookSecret = $"whsec_{Convert.ToBase64String(Key)}" }),
            new FixedTimeProvider(Now));

    private static string Timestamp(DateTimeOffset at) => at.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);

    [Fact]
    public void IsValid_CorrectSignature_ReturnsTrue()
    {
        var timestamp = Timestamp(Now);
        var signature = WebhookSignature.Sign(Key, WebhookId, timestamp, Body);

        Assert.True(CreateVerifier().IsValid(WebhookId, timestamp, signature, Body));
    }

    [Fact]
    public void IsValid_OneOfSeveralSignaturesMatches_ReturnsTrue()
    {
        var timestamp = Timestamp(Now);
        var oldKeySignature = WebhookSignature.Sign(RandomNumberGenerator.GetBytes(32), WebhookId, timestamp, Body);
        var signature = $"{oldKeySignature} {WebhookSignature.Sign(Key, WebhookId, timestamp, Body)}";

        Assert.True(CreateVerifier().IsValid(WebhookId, timestamp, signature, Body));
    }

    [Fact]
    public void IsValid_BodyChanged_ReturnsFalse()
    {
        var timestamp = Timestamp(Now);
        var signature = WebhookSignature.Sign(Key, WebhookId, timestamp, Body);

        Assert.False(CreateVerifier().IsValid(WebhookId, timestamp, signature, Body.Replace("succeeded", "failed", StringComparison.Ordinal)));
    }

    [Fact]
    public void IsValid_WebhookIdChanged_ReturnsFalse()
    {
        var timestamp = Timestamp(Now);
        var signature = WebhookSignature.Sign(Key, WebhookId, timestamp, Body);

        Assert.False(CreateVerifier().IsValid("msg_2", timestamp, signature, Body));
    }

    [Theory]
    [InlineData(-301)]
    [InlineData(301)]
    public void IsValid_TimestampOutsideFiveMinutes_ReturnsFalse(int seconds)
    {
        var timestamp = Timestamp(Now.AddSeconds(seconds));
        var signature = WebhookSignature.Sign(Key, WebhookId, timestamp, Body);

        Assert.False(CreateVerifier().IsValid(WebhookId, timestamp, signature, Body));
    }

    [Fact]
    public void IsValid_TimestampExactlyFiveMinutesOld_ReturnsTrue()
    {
        var timestamp = Timestamp(Now.AddMinutes(-5));
        var signature = WebhookSignature.Sign(Key, WebhookId, timestamp, Body);

        Assert.True(CreateVerifier().IsValid(WebhookId, timestamp, signature, Body));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-number")]
    [InlineData("-1")]
    [InlineData("1.5")]
    public void IsValid_MissingOrMalformedTimestamp_ReturnsFalse(string? timestamp)
    {
        var signature = WebhookSignature.Sign(Key, WebhookId, Timestamp(Now), Body);

        Assert.False(CreateVerifier().IsValid(WebhookId, timestamp, signature, Body));
    }

    [Fact]
    public void IsValid_MissingWebhookId_ReturnsFalse()
    {
        var timestamp = Timestamp(Now);
        var signature = WebhookSignature.Sign(Key, "", timestamp, Body);

        Assert.False(CreateVerifier().IsValid("", timestamp, signature, Body));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("v1,not base64!")]
    [InlineData("v1,AAAAAAAAAAAAAAAAAAAAAA==")]
    public void IsValid_MissingOrMalformedSignature_ReturnsFalse(string? signature)
    {
        Assert.False(CreateVerifier().IsValid(WebhookId, Timestamp(Now), signature, Body));
    }

    [Fact]
    public void IsValid_RightHashWithUnknownVersion_ReturnsFalse()
    {
        var timestamp = Timestamp(Now);
        var signature = WebhookSignature.Sign(Key, WebhookId, timestamp, Body).Replace("v1,", "v2,", StringComparison.Ordinal);

        Assert.False(CreateVerifier().IsValid(WebhookId, timestamp, signature, Body));
    }
}
