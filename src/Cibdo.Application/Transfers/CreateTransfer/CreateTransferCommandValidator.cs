using Cibdo.Domain.Ledger;
using Cibdo.Domain.Users;

using FluentValidation;

namespace Cibdo.Application.Transfers.CreateTransfer;

public sealed class CreateTransferCommandValidator : AbstractValidator<CreateTransferCommand>
{
    public CreateTransferCommandValidator()
    {
        RuleFor(c => c.IdempotencyKey)
            .NotEmpty()
            .MaximumLength(LedgerTransaction.MaxIdempotencyKeyLength);

        RuleFor(c => c.Recipient)
            .NotEmpty()
            .MaximumLength(User.MaxEmailLength);

        RuleFor(c => c.Currency)
            .NotEmpty()
            .Matches("^[a-zA-Z]{3}$")
            .WithMessage("Currency must be a 3-letter code, for example USD.");

        RuleFor(c => c.Amount)
            .GreaterThan(0);

        RuleFor(c => c.Note)
            .Must(note => LedgerTransaction.NormalizeNote(note) is not { Length: > LedgerTransaction.MaxNoteLength })
            .WithMessage("A note can be at most 140 characters.")
            .Must(note => note is null || !note.Any(char.IsControl))
            .WithMessage("A note can't contain line breaks or other control characters.");
    }
}
