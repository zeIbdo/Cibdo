using Cibdo.Application.Abstractions.Data;
using Cibdo.Domain.Audit;
using Cibdo.Domain.Common;
using Cibdo.Domain.Wallets;

using Mediator;

namespace Cibdo.Application.Wallets.FreezeWallet;

public sealed class FreezeWalletCommandHandler : ICommandHandler<FreezeWalletCommand, Result>
{
    private readonly IWalletRepository _walletRepository;
    private readonly IAuditEntryRepository _auditEntryRepository;
    private readonly IUnitOfWork _unitOfWork;

    public FreezeWalletCommandHandler(
        IWalletRepository walletRepository,
        IAuditEntryRepository auditEntryRepository,
        IUnitOfWork unitOfWork)
    {
        _walletRepository = walletRepository;
        _auditEntryRepository = auditEntryRepository;
        _unitOfWork = unitOfWork;
    }

    public async ValueTask<Result> Handle(FreezeWalletCommand command, CancellationToken cancellationToken)
    {
        var wallet = await _walletRepository.GetByUserIdAsync(command.UserId, cancellationToken);
        if (wallet is null)
        {
            return WalletErrors.NotFound;
        }
        var walletResult = wallet.Freeze();
        if (!walletResult.IsSuccess)
        {
            return walletResult.Error;
        }
        var auditEntryResult = AuditEntry.Create(command.AdminId, AuditAction.WalletFrozen, command.UserId, command.Reason);
        if (!auditEntryResult.IsSuccess)
        {
            return auditEntryResult.Error;
        }
        _auditEntryRepository.Add(auditEntryResult.Value);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
