using Cibdo.Domain.Common;

namespace Cibdo.Domain.Wallets;

public sealed class Wallet : Entity<Guid>, IHasTimestamps
{
    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? UpdatedAt { get; private set; }
    public Guid UserId { get; private set; }
    public WalletStatus Status { get; private set; }
    public bool CanTransact => Status == WalletStatus.Active;
    private Wallet()
    {

    }
    private Wallet(Guid id, Guid userId) : base(id)
    {
        UserId = userId;
        Status = WalletStatus.Active;
    }
    public static Result<Wallet> Create(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            return WalletErrors.InvalidUser;
        }
        return new Wallet(Guid.CreateVersion7(), userId);
    }
    public Result Freeze()
    {
        if (Status == WalletStatus.Frozen)
        {
            return WalletErrors.AlreadyFrozen;
        }
        if (Status == WalletStatus.Closed)
        {
            return WalletErrors.Closed;
        }
        Status = WalletStatus.Frozen;
        return Result.Success();
    }
    public Result Unfreeze()
    {
        if (Status == WalletStatus.Active)
        {
            return WalletErrors.NotFrozen;
        }
        if (Status == WalletStatus.Closed)
        {
            return WalletErrors.Closed;
        }
        Status = WalletStatus.Active;
        return Result.Success();
    }
    public Result Close()
    {
        if (Status == WalletStatus.Closed)
        {
            return WalletErrors.AlreadyClosed;
        }
        Status = WalletStatus.Closed;
        return Result.Success();
    }
}
