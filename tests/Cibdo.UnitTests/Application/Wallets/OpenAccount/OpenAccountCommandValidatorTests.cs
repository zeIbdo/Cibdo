using Cibdo.Application.Wallets.OpenAccount;

using FluentValidation.TestHelper;

namespace Cibdo.UnitTests.Application.Wallets.OpenAccount;

public class OpenAccountCommandValidatorTests
{
    private readonly OpenAccountCommandValidator _validator = new();

    [Theory]
    [InlineData("USD")]
    [InlineData("usd")]
    public void Validate_ThreeLetterCode_HasNoErrors(string currency)
    {
        var result = _validator.TestValidate(new OpenAccountCommand(Guid.CreateVersion7(), currency));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData("US")]
    [InlineData("USDT")]
    [InlineData("U1D")]
    [InlineData(" US")]
    public void Validate_InvalidCode_HasCurrencyError(string currency)
    {
        var result = _validator.TestValidate(new OpenAccountCommand(Guid.CreateVersion7(), currency));

        result.ShouldHaveValidationErrorFor(c => c.Currency);
    }
}
