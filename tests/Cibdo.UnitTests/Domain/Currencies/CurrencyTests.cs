using Cibdo.Domain.Currencies;

namespace Cibdo.UnitTests.Domain.Currencies;

public class CurrencyTests
{
    [Fact]
    public void Create_ValidInput_ReturnsActiveCurrency()
    {
        var result = Currency.Create("AZN", 2);

        Assert.True(result.IsSuccess);
        Assert.Equal("AZN", result.Value.Code);
        Assert.Equal(2, result.Value.DecimalPlaces);
        Assert.True(result.Value.IsActive);
    }

    [Fact]
    public void Create_LowercaseCodeWithSpaces_NormalizesCode()
    {
        var result = Currency.Create(" usd ", 2);

        Assert.True(result.IsSuccess);
        Assert.Equal("USD", result.Value.Code);
        Assert.Equal("USD", result.Value.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("US")]
    [InlineData("USDX")]
    [InlineData("U5D")]
    public void Create_InvalidCode_ReturnsInvalidCodeError(string? code)
    {
        var result = Currency.Create(code!, 2);

        Assert.True(result.IsFailure);
        Assert.Equal(CurrencyErrors.InvalidCode, result.Error);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(5)]
    public void Create_DecimalPlacesOutOfRange_ReturnsInvalidDecimalPlacesError(short decimalPlaces)
    {
        var result = Currency.Create("AZN", decimalPlaces);

        Assert.True(result.IsFailure);
        Assert.Equal(CurrencyErrors.InvalidDecimalPlaces, result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void Create_DecimalPlacesAtBoundary_Succeeds(short decimalPlaces)
    {
        var result = Currency.Create("JPY", decimalPlaces);

        Assert.True(result.IsSuccess);
        Assert.Equal(decimalPlaces, result.Value.DecimalPlaces);
    }

    [Fact]
    public void Deactivate_ActiveCurrency_MakesItInactive()
    {
        var currency = Currency.Create("AZN", 2).Value;

        var result = currency.Deactivate();

        Assert.True(result.IsSuccess);
        Assert.False(currency.IsActive);
    }

    [Fact]
    public void Deactivate_AlreadyInactive_ReturnsAlreadyInactiveError()
    {
        var currency = Currency.Create("AZN", 2).Value;
        currency.Deactivate();

        var result = currency.Deactivate();

        Assert.True(result.IsFailure);
        Assert.Equal(CurrencyErrors.AlreadyInactive, result.Error);
    }

    [Fact]
    public void Activate_InactiveCurrency_MakesItActive()
    {
        var currency = Currency.Create("AZN", 2).Value;
        currency.Deactivate();

        var result = currency.Activate();

        Assert.True(result.IsSuccess);
        Assert.True(currency.IsActive);
    }

    [Fact]
    public void Activate_AlreadyActive_ReturnsAlreadyActiveError()
    {
        var currency = Currency.Create("AZN", 2).Value;

        var result = currency.Activate();

        Assert.True(result.IsFailure);
        Assert.Equal(CurrencyErrors.AlreadyActive, result.Error);
    }

    [Fact]
    public void Equality_SameCode_AreEqual()
    {
        var first = Currency.Create("AZN", 2).Value;
        var second = Currency.Create("azn", 3).Value;

        Assert.Equal(first, second);
    }
}
