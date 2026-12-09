using Cibdo.Application.Authentication.Login;

using FluentValidation.TestHelper;

namespace Cibdo.UnitTests.Application.Authentication.Login;

public class LoginCommandValidatorTests
{
    private readonly LoginCommandValidator _validator = new();

    [Theory]
    [InlineData("ali")]
    [InlineData("ali@mail.com")]
    public void Validate_UsernameOrEmail_HasNoErrors(string login)
    {
        var result = _validator.TestValidate(new LoginCommand(login, "any password"));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_WeakPassword_IsAccepted()
    {
        var result = _validator.TestValidate(new LoginCommand("ali", "abc"));

        result.ShouldNotHaveValidationErrorFor(c => c.Password);
    }

    [Fact]
    public void Validate_EmptyLogin_HasLoginError()
    {
        var result = _validator.TestValidate(new LoginCommand(string.Empty, "Secret123!"));

        result.ShouldHaveValidationErrorFor(c => c.Login);
    }

    [Fact]
    public void Validate_EmptyPassword_HasPasswordError()
    {
        var result = _validator.TestValidate(new LoginCommand("ali", string.Empty));

        result.ShouldHaveValidationErrorFor(c => c.Password);
    }

    [Fact]
    public void Validate_PasswordLongerThan128_HasPasswordError()
    {
        var result = _validator.TestValidate(new LoginCommand("ali", new string('a', 129)));

        result.ShouldHaveValidationErrorFor(c => c.Password);
    }
}
