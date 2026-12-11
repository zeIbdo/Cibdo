using Cibdo.Application.Abstractions.Validation;
using Cibdo.Domain.Users;

using FluentValidation;

namespace Cibdo.Application.Authentication.Login;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(c => c.Login)
            .NotEmpty()
            .MaximumLength(User.MaxEmailLength);

        RuleFor(c => c.Password)
            .NotEmpty()
            .MaximumLength(PasswordRules.MaxLength);
    }
}
