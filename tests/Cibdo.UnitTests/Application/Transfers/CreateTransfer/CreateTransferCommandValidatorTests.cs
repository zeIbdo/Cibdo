using Cibdo.Application.Transfers.CreateTransfer;

using FluentValidation.TestHelper;

namespace Cibdo.UnitTests.Application.Transfers.CreateTransfer;

public class CreateTransferCommandValidatorTests
{
    private readonly CreateTransferCommandValidator _validator = new();

    private static CreateTransferCommand ValidCommand() =>
        new(Guid.CreateVersion7(), Guid.NewGuid().ToString(), "vali", "AZN", 1_000);

    [Fact]
    public void Validate_ValidCommand_HasNoErrors()
    {
        var result = _validator.TestValidate(ValidCommand());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    public void Validate_AmountNotPositive_HasAmountError(long amount)
    {
        var result = _validator.TestValidate(ValidCommand() with { Amount = amount });

        result.ShouldHaveValidationErrorFor(c => c.Amount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("US")]
    [InlineData("U1D")]
    public void Validate_InvalidCurrency_HasCurrencyError(string currency)
    {
        var result = _validator.TestValidate(ValidCommand() with { Currency = currency });

        result.ShouldHaveValidationErrorFor(c => c.Currency);
    }

    [Fact]
    public void Validate_EmptyRecipient_HasRecipientError()
    {
        var result = _validator.TestValidate(ValidCommand() with { Recipient = "" });

        result.ShouldHaveValidationErrorFor(c => c.Recipient);
    }

    [Fact]
    public void Validate_IdempotencyKeyOver100Characters_HasIdempotencyKeyError()
    {
        var result = _validator.TestValidate(ValidCommand() with { IdempotencyKey = new string('k', 101) });

        result.ShouldHaveValidationErrorFor(c => c.IdempotencyKey);
    }
}
