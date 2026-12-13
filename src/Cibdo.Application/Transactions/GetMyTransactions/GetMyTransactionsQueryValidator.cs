using FluentValidation;

namespace Cibdo.Application.Transactions.GetMyTransactions;

public sealed class GetMyTransactionsQueryValidator : AbstractValidator<GetMyTransactionsQuery>
{
    public const int MaxLimit = 100;

    public GetMyTransactionsQueryValidator()
    {
        RuleFor(q => q.Currency)
            .Matches("^[a-zA-Z]{3}$")
            .WithMessage("Currency must be a 3-letter code, for example USD.")
            .When(q => q.Currency is not null);

        RuleFor(q => q.Direction)
            .Must(direction => TransactionFilters.TryParseDirection(direction, out _))
            .WithMessage("Direction must be 'in' or 'out'.")
            .When(q => q.Direction is not null);

        RuleFor(q => q.Type)
            .Must(type => TransactionFilters.TryParseType(type, out _))
            .WithMessage("Type must be transfer, deposit, withdrawal or reversal.")
            .When(q => q.Type is not null);

        RuleFor(q => q.Limit)
            .InclusiveBetween(1, MaxLimit)
            .When(q => q.Limit is not null);

        RuleFor(q => q.To)
            .GreaterThan(q => q.From)
            .WithMessage("'to' must be later than 'from'.")
            .When(q => q.From is not null && q.To is not null);

        RuleFor(q => q.Cursor)
            .Must(cursor => HistoryCursor.TryDecode(cursor, out _))
            .WithMessage("The cursor is not valid. Use the nextCursor value from the previous page.")
            .When(q => q.Cursor is not null);
    }
}
