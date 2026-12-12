using Cibdo.Application.Abstractions.Validation;
using Cibdo.Application.Authentication.ChangePassword;

using FluentValidation.TestHelper;

namespace Cibdo.UnitTests.Application.Authentication.ChangePassword;

public class ChangePasswordCommandValidatorTests
{
    private readonly FakePwnedPasswordChecker _pwnedPasswordChecker = new("Password1!");

    private readonly ChangePasswordCommandValidator _validator;

    public ChangePasswordCommandValidatorTests()
    {
        _validator = new ChangePasswordCommandValidator(_pwnedPasswordChecker);
    }

    private static ChangePasswordCommand ValidCommand() =>
        new(Guid.CreateVersion7(), "OldSecret1!", "NewSecret2!");

    [Fact]
    public async Task Validate_ValidCommand_HasNoErrors()
    {
        var result = await _validator.TestValidateAsync(ValidCommand());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validate_EmptyCurrentPassword_HasCurrentPasswordError()
    {
        var result = await _validator.TestValidateAsync(ValidCommand() with { CurrentPassword = "" });

        result.ShouldHaveValidationErrorFor(c => c.CurrentPassword);
    }

    [Fact]
    public async Task Validate_NewPasswordSameAsCurrent_HasNewPasswordError()
    {
        var result = await _validator.TestValidateAsync(ValidCommand() with { NewPassword = "OldSecret1!" });

        result.ShouldHaveValidationErrorFor(c => c.NewPassword)
            .WithErrorMessage("The new password must be different from the current password.");
    }

    [Fact]
    public async Task Validate_PwnedNewPassword_HasPwnedError()
    {
        var result = await _validator.TestValidateAsync(ValidCommand() with { NewPassword = "Password1!" });

        result.ShouldHaveValidationErrorFor(c => c.NewPassword).WithErrorMessage(PasswordRules.PwnedMessage);
    }

    [Fact]
    public async Task Validate_NewPasswordSameAsCurrent_DoesNotCallPwnedCheck()
    {
        await _validator.TestValidateAsync(ValidCommand() with { NewPassword = "OldSecret1!" });

        Assert.Equal(0, _pwnedPasswordChecker.Calls);
    }

    [Theory]
    [InlineData("Short1!")]
    [InlineData("newsecret2!")]
    [InlineData("NewSecret!!")]
    [InlineData("NewSecret22")]
    public async Task Validate_WeakNewPassword_HasNewPasswordError(string newPassword)
    {
        var result = await _validator.TestValidateAsync(ValidCommand() with { NewPassword = newPassword });

        result.ShouldHaveValidationErrorFor(c => c.NewPassword);
    }
}
