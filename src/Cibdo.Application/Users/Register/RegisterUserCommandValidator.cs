using Cibdo.Application.Abstractions.Authentication;
using Cibdo.Application.Abstractions.Validation;
using Cibdo.Domain.Users;

using FluentValidation;

namespace Cibdo.Application.Users.Register;

public sealed class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator(IPwnedPasswordChecker pwnedPasswordChecker)
    {
        RuleFor(c => c.Username)
            .NotEmpty()
            .Length(User.MinUsernameLength, User.MaxUsernameLength)
            .Matches("^[a-zA-Z][a-zA-Z0-9_]*$")
            .WithMessage("Username must start with a letter and contain only letters, digits and underscores.");

        RuleFor(c => c.Email)
            .NotEmpty()
            .MaximumLength(User.MaxEmailLength)
            .EmailAddress();

        RuleFor(c => c.Password)
            .Password()
            .DependentRules(() => RuleFor(c => c.Password).NotPwned(pwnedPasswordChecker));

        RuleFor(c => c.Phone)
            .Matches(@"^\+(?:[ -]?[0-9]){8,15}$")
            .WithMessage("Phone must be in international format, for example +994501234567.")
            .When(c => !string.IsNullOrWhiteSpace(c.Phone));
    }
}
