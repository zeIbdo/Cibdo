using Cibdo.Domain.Users;

using FluentValidation;

namespace Cibdo.Application.Users.Register;

public sealed class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public const int MinPasswordLength = 8;
    public const int MaxPasswordLength = 128;

    public RegisterUserCommandValidator()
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
            .NotEmpty()
            .Length(MinPasswordLength, MaxPasswordLength)
            .Matches("[A-Z]").WithMessage("Password must contain an uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain a lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain a digit.")
            .Matches("[^a-zA-Z0-9]").WithMessage("Password must contain a symbol.");

        RuleFor(c => c.Phone)
            .Matches(@"^\+(?:[ -]?[0-9]){8,15}$")
            .WithMessage("Phone must be in international format, for example +994501234567.")
            .When(c => !string.IsNullOrWhiteSpace(c.Phone));
    }
}
