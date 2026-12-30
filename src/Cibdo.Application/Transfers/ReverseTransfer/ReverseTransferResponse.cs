namespace Cibdo.Application.Transfers.ReverseTransfer;

public sealed record ReverseTransferResponse(
    Guid ReversalId,
    string Currency,
    long Refunded,
    long TakenFromRecipient,
    long CoveredByCibdo);
