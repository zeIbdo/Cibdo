using Cibdo.Domain.Common;

namespace Cibdo.UnitTests.Domain.Common;

public class MoneyTests
{
    [Fact]
    public void Create_NegativeAmount_ReturnsNegativeAmountError()
    {
        var result = Money.Create(-1, "AZN");

        Assert.True(result.IsFailure);
        Assert.Equal(MoneyErrors.NegativeAmount, result.Error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("AZ")]
    [InlineData("AZNX")]
    [InlineData("A1N")]
    public void Create_InvalidCurrencyCode_ReturnsInvalidCurrencyCodeError(string? currency)
    {
        var result = Money.Create(100, currency!);

        Assert.True(result.IsFailure);
        Assert.Equal(MoneyErrors.InvalidCurrencyCode, result.Error);
    }

    [Fact]
    public void Create_LowercaseCodeWithSpaces_NormalizesToUppercase()
    {
        var result = Money.Create(100, " azn ");

        Assert.True(result.IsSuccess);
        Assert.Equal("AZN", result.Value.Currency);
    }

    [Fact]
    public void Create_ZeroAmount_Succeeds()
    {
        var result = Money.Create(0, "AZN");

        Assert.True(result.IsSuccess);
        Assert.Equal(0, result.Value.Amount);
    }

    [Fact]
    public void Add_SameCurrency_ReturnsSum()
    {
        var first = Money.Create(150, "AZN").Value;
        var second = Money.Create(250, "AZN").Value;

        var result = first.Add(second);

        Assert.True(result.IsSuccess);
        Assert.Equal(400, result.Value.Amount);
        Assert.Equal("AZN", result.Value.Currency);
    }

    [Fact]
    public void Add_DifferentCurrencies_ReturnsCurrencyMismatchError()
    {
        var azn = Money.Create(100, "AZN").Value;
        var usd = Money.Create(100, "USD").Value;

        var result = azn.Add(usd);

        Assert.True(result.IsFailure);
        Assert.Equal(MoneyErrors.CurrencyMismatch, result.Error);
    }

    [Fact]
    public void Add_ResultOverflowsLong_Throws()
    {
        var max = Money.Create(long.MaxValue, "AZN").Value;
        var one = Money.Create(1, "AZN").Value;

        Assert.Throws<OverflowException>(() => max.Add(one));
    }

    [Fact]
    public void Subtract_SameCurrency_ReturnsDifference()
    {
        var first = Money.Create(400, "AZN").Value;
        var second = Money.Create(150, "AZN").Value;

        var result = first.Subtract(second);

        Assert.True(result.IsSuccess);
        Assert.Equal(250, result.Value.Amount);
    }

    [Fact]
    public void Subtract_BelowZero_ReturnsNegativeResultError()
    {
        var first = Money.Create(100, "AZN").Value;
        var second = Money.Create(150, "AZN").Value;

        var result = first.Subtract(second);

        Assert.True(result.IsFailure);
        Assert.Equal(MoneyErrors.NegativeResult, result.Error);
    }

    [Fact]
    public void Subtract_DifferentCurrencies_ReturnsCurrencyMismatchError()
    {
        var azn = Money.Create(100, "AZN").Value;
        var usd = Money.Create(50, "USD").Value;

        var result = azn.Subtract(usd);

        Assert.True(result.IsFailure);
        Assert.Equal(MoneyErrors.CurrencyMismatch, result.Error);
    }

    [Fact]
    public void Equality_SameAmountAndCurrency_AreEqual()
    {
        var first = Money.Create(100, "AZN").Value;
        var second = Money.Create(100, "azn").Value;

        Assert.Equal(first, second);
        Assert.True(first == second);
    }
}
