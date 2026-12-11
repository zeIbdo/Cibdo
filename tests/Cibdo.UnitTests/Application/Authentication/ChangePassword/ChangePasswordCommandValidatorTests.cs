using Cibdo.Application.Authentication.ChangePassword;

using FluentValidation.TestHelper;

namespace Cibdo.UnitTests.Application.Authentication.ChangePassword;

public class ChangePasswordCommandValidatorTests
{
    private readonly ChangePasswordCommandValidator _validator = new();

    private static ChangePasswordCommand ValidCommand() =>
        new(Guid.CreateVersion7(), "OldSecret1!", "NewSecret2!");

    [Fact]
    public void Validate_ValidCommand_HasNoErrors()
    {
        var result = _validator.TestValidate(ValidCommand());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_EmptyCurrentPassword_HasCurrentPasswordError()
    {
        var result = _validator.TestValidate(ValidCommand() with { CurrentPassword = "" });

        result.ShouldHaveValidationErrorFor(c => c.CurrentPassword);
    }

    [Fact]
    public void Validate_NewPasswordSameAsCurrent_HasNewPasswordError()
    {
        var result = _validator.TestValidate(ValidCommand() with { NewPassword = "OldSecret1!" });

        result.ShouldHaveValidationErrorFor(c => c.NewPassword)
            .WithErrorMessage("The new password must be different from the current password.");
    }

    [Theory]
    [InlineData("Short1!")]
    [InlineData("newsecret2!")]
    [InlineData("NewSecret!!")]
    [InlineData("NewSecret22")]
    public void Validate_WeakNewPassword_HasNewPasswordError(string newPassword)
    {
        var result = _validator.TestValidate(ValidCommand() with { NewPassword = newPassword });

        result.ShouldHaveValidationErrorFor(c => c.NewPassword);
    }
}
