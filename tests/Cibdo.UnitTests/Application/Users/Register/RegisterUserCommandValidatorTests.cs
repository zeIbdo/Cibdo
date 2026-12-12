using Cibdo.Application.Abstractions.Validation;
using Cibdo.Application.Users.Register;

using FluentValidation.TestHelper;

namespace Cibdo.UnitTests.Application.Users.Register;

public class RegisterUserCommandValidatorTests
{
    private readonly FakePwnedPasswordChecker _pwnedPasswordChecker = new("Password1!");

    private readonly RegisterUserCommandValidator _validator;

    public RegisterUserCommandValidatorTests()
    {
        _validator = new RegisterUserCommandValidator(_pwnedPasswordChecker);
    }

    private static RegisterUserCommand ValidCommand() =>
        new("ali_99", "ali@mail.com", "Secret123!", "+994501234567");

    [Fact]
    public async Task Validate_ValidCommand_HasNoErrors()
    {
        var result = await _validator.TestValidateAsync(ValidCommand());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validate_WithoutPhone_HasNoErrors()
    {
        var result = await _validator.TestValidateAsync(ValidCommand() with { Phone = null });

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("1ali")]
    [InlineData("ali-99")]
    [InlineData("abcdefghijklmnopqrstuvwxyz12345")]
    public async Task Validate_InvalidUsername_HasUsernameError(string username)
    {
        var result = await _validator.TestValidateAsync(ValidCommand() with { Username = username });

        result.ShouldHaveValidationErrorFor(c => c.Username);
    }

    [Theory]
    [InlineData("")]
    [InlineData("nope")]
    [InlineData("ali.mail.com")]
    public async Task Validate_InvalidEmail_HasEmailError(string email)
    {
        var result = await _validator.TestValidateAsync(ValidCommand() with { Email = email });

        result.ShouldHaveValidationErrorFor(c => c.Email);
    }

    [Fact]
    public async Task Validate_PasswordTooShort_HasPasswordError()
    {
        var result = await _validator.TestValidateAsync(ValidCommand() with { Password = "Sec12!x" });

        result.ShouldHaveValidationErrorFor(c => c.Password);
    }

    [Fact]
    public async Task Validate_PasswordTooLong_HasPasswordError()
    {
        var password = "Aa1!" + new string('a', PasswordRules.MaxLength);

        var result = await _validator.TestValidateAsync(ValidCommand() with { Password = password });

        result.ShouldHaveValidationErrorFor(c => c.Password);
    }

    [Theory]
    [InlineData("secret123!", "Password must contain an uppercase letter.")]
    [InlineData("SECRET123!", "Password must contain a lowercase letter.")]
    [InlineData("Secretabc!", "Password must contain a digit.")]
    [InlineData("Secret1234", "Password must contain a symbol.")]
    public async Task Validate_PasswordMissingCharacterType_HasMatchingError(string password, string expectedMessage)
    {
        var result = await _validator.TestValidateAsync(ValidCommand() with { Password = password });

        result.ShouldHaveValidationErrorFor(c => c.Password).WithErrorMessage(expectedMessage);
    }

    [Fact]
    public async Task Validate_PwnedPassword_HasPwnedError()
    {
        var result = await _validator.TestValidateAsync(ValidCommand() with { Password = "Password1!" });

        result.ShouldHaveValidationErrorFor(c => c.Password).WithErrorMessage(PasswordRules.PwnedMessage);
    }

    [Fact]
    public async Task Validate_WeakPassword_DoesNotCallPwnedCheck()
    {
        await _validator.TestValidateAsync(ValidCommand() with { Password = "short" });

        Assert.Equal(0, _pwnedPasswordChecker.Calls);
    }

    [Theory]
    [InlineData("123")]
    [InlineData("994501234567")]
    [InlineData("+99450")]
    [InlineData("+99450abc4567")]
    public async Task Validate_InvalidPhone_HasPhoneError(string phone)
    {
        var result = await _validator.TestValidateAsync(ValidCommand() with { Phone = phone });

        result.ShouldHaveValidationErrorFor(c => c.Phone);
    }

    [Theory]
    [InlineData("+994 50 123 45 67")]
    [InlineData("+994-50-123-45-67")]
    public async Task Validate_PhoneWithSeparators_HasNoPhoneError(string phone)
    {
        var result = await _validator.TestValidateAsync(ValidCommand() with { Phone = phone });

        result.ShouldNotHaveValidationErrorFor(c => c.Phone);
    }
}
