using Cibdo.Application.Abstractions.Validation;
using Cibdo.Application.Users.Register;

using FluentValidation.TestHelper;

namespace Cibdo.UnitTests.Application.Users.Register;

public class RegisterUserCommandValidatorTests
{
    private readonly RegisterUserCommandValidator _validator = new();

    private static RegisterUserCommand ValidCommand() =>
        new("ali_99", "ali@mail.com", "Secret123!", "+994501234567");

    [Fact]
    public void Validate_ValidCommand_HasNoErrors()
    {
        var result = _validator.TestValidate(ValidCommand());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_WithoutPhone_HasNoErrors()
    {
        var result = _validator.TestValidate(ValidCommand() with { Phone = null });

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("1ali")]
    [InlineData("ali-99")]
    [InlineData("abcdefghijklmnopqrstuvwxyz12345")]
    public void Validate_InvalidUsername_HasUsernameError(string username)
    {
        var result = _validator.TestValidate(ValidCommand() with { Username = username });

        result.ShouldHaveValidationErrorFor(c => c.Username);
    }

    [Theory]
    [InlineData("")]
    [InlineData("nope")]
    [InlineData("ali.mail.com")]
    public void Validate_InvalidEmail_HasEmailError(string email)
    {
        var result = _validator.TestValidate(ValidCommand() with { Email = email });

        result.ShouldHaveValidationErrorFor(c => c.Email);
    }

    [Fact]
    public void Validate_PasswordTooShort_HasPasswordError()
    {
        var result = _validator.TestValidate(ValidCommand() with { Password = "Sec12!x" });

        result.ShouldHaveValidationErrorFor(c => c.Password);
    }

    [Fact]
    public void Validate_PasswordTooLong_HasPasswordError()
    {
        var password = "Aa1!" + new string('a', PasswordRules.MaxLength);

        var result = _validator.TestValidate(ValidCommand() with { Password = password });

        result.ShouldHaveValidationErrorFor(c => c.Password);
    }

    [Theory]
    [InlineData("secret123!", "Password must contain an uppercase letter.")]
    [InlineData("SECRET123!", "Password must contain a lowercase letter.")]
    [InlineData("Secretabc!", "Password must contain a digit.")]
    [InlineData("Secret1234", "Password must contain a symbol.")]
    public void Validate_PasswordMissingCharacterType_HasMatchingError(string password, string expectedMessage)
    {
        var result = _validator.TestValidate(ValidCommand() with { Password = password });

        result.ShouldHaveValidationErrorFor(c => c.Password).WithErrorMessage(expectedMessage);
    }

    [Theory]
    [InlineData("123")]
    [InlineData("994501234567")]
    [InlineData("+99450")]
    [InlineData("+99450abc4567")]
    public void Validate_InvalidPhone_HasPhoneError(string phone)
    {
        var result = _validator.TestValidate(ValidCommand() with { Phone = phone });

        result.ShouldHaveValidationErrorFor(c => c.Phone);
    }

    [Theory]
    [InlineData("+994 50 123 45 67")]
    [InlineData("+994-50-123-45-67")]
    public void Validate_PhoneWithSeparators_HasNoPhoneError(string phone)
    {
        var result = _validator.TestValidate(ValidCommand() with { Phone = phone });

        result.ShouldNotHaveValidationErrorFor(c => c.Phone);
    }
}
