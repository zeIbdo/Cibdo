namespace Cibdo.Application.Transfers.CreateTransfer;

public sealed record CreateTransferResult(TransferResponse Transfer, bool Replayed);
