using FluentValidation;

namespace Cibdo.Application.Users.FindUser;

public sealed class FindUserQueryValidator : AbstractValidator<FindUserQuery>
{
    public FindUserQueryValidator()
    {
        RuleFor(q => q.Login).NotEmpty();
    }
}
