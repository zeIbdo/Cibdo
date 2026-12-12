using Cibdo.Application.Abstractions.Authentication;
using Cibdo.Application.Abstractions.Validation;

using FluentValidation;

namespace Cibdo.Application.Authentication.ChangePassword;

public sealed class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator(IPwnedPasswordChecker pwnedPasswordChecker)
    {
        RuleFor(c => c.CurrentPassword)
            .NotEmpty()
            .MaximumLength(PasswordRules.MaxLength);

        RuleFor(c => c.NewPassword)
            .Password()
            .NotEqual(c => c.CurrentPassword)
            .WithMessage("The new password must be different from the current password.")
            .DependentRules(() => RuleFor(c => c.NewPassword).NotPwned(pwnedPasswordChecker));
    }
}
