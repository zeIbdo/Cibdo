using Cibdo.Application.Payments.CreateWithdrawal;

using FluentValidation.TestHelper;

namespace Cibdo.UnitTests.Application.Payments.CreateWithdrawal;

public class CreateWithdrawalCommandValidatorTests
{
    private readonly CreateWithdrawalCommandValidator _validator = new();

    private static CreateWithdrawalCommand ValidCommand() =>
        new(Guid.CreateVersion7(), Guid.NewGuid().ToString(), "AZN", 5_000);

    [Fact]
    public void Validate_ValidCommand_HasNoErrors()
    {
        _validator.TestValidate(ValidCommand()).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-5L)]
    public void Validate_AmountNotPositive_HasAmountError(long amount)
    {
        _validator.TestValidate(ValidCommand() with { Amount = amount }).ShouldHaveValidationErrorFor(c => c.Amount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("US")]
    [InlineData("U5D")]
    public void Validate_InvalidCurrency_HasCurrencyError(string currency)
    {
        _validator.TestValidate(ValidCommand() with { Currency = currency }).ShouldHaveValidationErrorFor(c => c.Currency);
    }

    [Fact]
    public void Validate_IdempotencyKeyOver100Characters_HasIdempotencyKeyError()
    {
        _validator.TestValidate(ValidCommand() with { IdempotencyKey = new string('k', 101) })
            .ShouldHaveValidationErrorFor(c => c.IdempotencyKey);
    }
}
