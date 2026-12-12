using Cibdo.Application.Abstractions.Authentication;

using FluentValidation;

namespace Cibdo.Application.Abstractions.Validation;

public static class PasswordRules
{
    public const int MinLength = 8;
    public const int MaxLength = 128;
    public const string PwnedMessage = "This password has appeared in a data breach. Choose a different one.";

    public static IRuleBuilderOptions<T, string> Password<T>(this IRuleBuilder<T, string> ruleBuilder)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);

        return ruleBuilder
            .NotEmpty()
            .Length(MinLength, MaxLength)
            .Matches("[A-Z]").WithMessage("Password must contain an uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain a lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain a digit.")
            .Matches("[^a-zA-Z0-9]").WithMessage("Password must contain a symbol.");
    }

    public static IRuleBuilderOptions<T, string> NotPwned<T>(this IRuleBuilder<T, string> ruleBuilder, IPwnedPasswordChecker pwnedPasswordChecker)
    {
        ArgumentNullException.ThrowIfNull(ruleBuilder);
        ArgumentNullException.ThrowIfNull(pwnedPasswordChecker);

        return ruleBuilder
            .MustAsync(async (password, cancellationToken) => !await pwnedPasswordChecker.IsPwnedAsync(password, cancellationToken))
            .WithMessage(PwnedMessage);
    }
}
