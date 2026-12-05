using Cibdo.Domain.Tiers;

namespace Cibdo.UnitTests.Domain.Tiers;

public class TierTests
{
    private static Tier CreateTier() => Tier.Create("Basic").Value;

    [Fact]
    public void Create_ValidName_ReturnsTierWithNoLimits()
    {
        var result = Tier.Create("Basic");

        Assert.True(result.IsSuccess);
        Assert.Equal("Basic", result.Value.Name);
        Assert.NotEqual(Guid.Empty, result.Value.Id);
        Assert.Empty(result.Value.Limits);
    }

    [Fact]
    public void Create_NameWithSpaces_TrimsName()
    {
        var result = Tier.Create("  Premium  ");

        Assert.True(result.IsSuccess);
        Assert.Equal("Premium", result.Value.Name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyName_ReturnsInvalidNameError(string? name)
    {
        var result = Tier.Create(name!);

        Assert.True(result.IsFailure);
        Assert.Equal(TierErrors.InvalidName, result.Error);
    }

    [Fact]
    public void Create_NameAtMaxLength_Succeeds()
    {
        var name = new string('a', Tier.MaxNameLength);

        var result = Tier.Create(name);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Create_NameOverMaxLength_ReturnsInvalidNameError()
    {
        var name = new string('a', Tier.MaxNameLength + 1);

        var result = Tier.Create(name);

        Assert.True(result.IsFailure);
        Assert.Equal(TierErrors.InvalidName, result.Error);
    }

    [Fact]
    public void Rename_ValidName_ChangesName()
    {
        var tier = CreateTier();

        var result = tier.Rename("  Gold ");

        Assert.True(result.IsSuccess);
        Assert.Equal("Gold", tier.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Rename_EmptyName_ReturnsErrorAndKeepsOldName(string name)
    {
        var tier = CreateTier();

        var result = tier.Rename(name);

        Assert.True(result.IsFailure);
        Assert.Equal(TierErrors.InvalidName, result.Error);
        Assert.Equal("Basic", tier.Name);
    }

    [Fact]
    public void SetLimit_NewCurrency_AddsLimit()
    {
        var tier = CreateTier();

        var result = tier.SetLimit("AZN", 500, 2000);

        Assert.True(result.IsSuccess);
        var limit = Assert.Single(tier.Limits);
        Assert.Equal(tier.Id, limit.TierId);
        Assert.Equal("AZN", limit.Currency);
        Assert.Equal(500, limit.MaxPerTransfer);
        Assert.Equal(2000, limit.DailyMax);
    }

    [Fact]
    public void SetLimit_ExistingCurrency_UpdatesLimit()
    {
        var tier = CreateTier();
        tier.SetLimit("AZN", 500, 2000);

        var result = tier.SetLimit("AZN", 800, 3000);

        Assert.True(result.IsSuccess);
        var limit = Assert.Single(tier.Limits);
        Assert.Equal(800, limit.MaxPerTransfer);
        Assert.Equal(3000, limit.DailyMax);
    }

    [Fact]
    public void SetLimit_SameCurrencyDifferentCase_DoesNotCreateDuplicate()
    {
        var tier = CreateTier();
        tier.SetLimit("AZN", 500, 2000);

        var result = tier.SetLimit(" azn ", 800, 3000);

        Assert.True(result.IsSuccess);
        var limit = Assert.Single(tier.Limits);
        Assert.Equal(800, limit.MaxPerTransfer);
    }

    [Fact]
    public void SetLimit_DifferentCurrencies_AddsSeparateLimits()
    {
        var tier = CreateTier();

        tier.SetLimit("AZN", 500, 2000);
        tier.SetLimit("USD", 300, 1000);

        Assert.Equal(2, tier.Limits.Count);
    }

    [Theory]
    [InlineData(0, 2000)]
    [InlineData(500, 0)]
    [InlineData(-1, 2000)]
    [InlineData(500, -1)]
    public void SetLimit_NonPositiveAmount_ReturnsInvalidLimitAmountError(long maxPerTransfer, long dailyMax)
    {
        var tier = CreateTier();

        var result = tier.SetLimit("AZN", maxPerTransfer, dailyMax);

        Assert.True(result.IsFailure);
        Assert.Equal(TierErrors.InvalidLimitAmount, result.Error);
        Assert.Empty(tier.Limits);
    }

    [Fact]
    public void SetLimit_MaxPerTransferAboveDailyMax_ReturnsError()
    {
        var tier = CreateTier();

        var result = tier.SetLimit("AZN", 3000, 2000);

        Assert.True(result.IsFailure);
        Assert.Equal(TierErrors.MaxPerTransferExceedsDailyMax, result.Error);
    }

    [Fact]
    public void SetLimit_MaxPerTransferEqualToDailyMax_Succeeds()
    {
        var tier = CreateTier();

        var result = tier.SetLimit("AZN", 2000, 2000);

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("AZ")]
    [InlineData("A1N")]
    public void SetLimit_InvalidCurrency_ReturnsInvalidCurrencyError(string? currency)
    {
        var tier = CreateTier();

        var result = tier.SetLimit(currency!, 500, 2000);

        Assert.True(result.IsFailure);
        Assert.Equal(TierErrors.InvalidCurrency, result.Error);
    }

    [Fact]
    public void SetLimit_InvalidUpdate_KeepsOldValues()
    {
        var tier = CreateTier();
        tier.SetLimit("AZN", 500, 2000);

        var result = tier.SetLimit("AZN", 3000, 2000);

        Assert.True(result.IsFailure);
        var limit = Assert.Single(tier.Limits);
        Assert.Equal(500, limit.MaxPerTransfer);
        Assert.Equal(2000, limit.DailyMax);
    }

    [Fact]
    public void GetLimit_ExistingCurrencyLowercase_ReturnsLimit()
    {
        var tier = CreateTier();
        tier.SetLimit("AZN", 500, 2000);

        var limit = tier.GetLimit("azn");

        Assert.NotNull(limit);
        Assert.Equal("AZN", limit.Currency);
    }

    [Fact]
    public void GetLimit_MissingCurrency_ReturnsNull()
    {
        var tier = CreateTier();
        tier.SetLimit("AZN", 500, 2000);

        Assert.Null(tier.GetLimit("USD"));
    }

    [Fact]
    public void GetLimit_InvalidCurrency_ReturnsNull()
    {
        var tier = CreateTier();
        tier.SetLimit("AZN", 500, 2000);

        Assert.Null(tier.GetLimit("A1"));
    }
}
