using Cibdo.Domain.Wallets;

namespace Cibdo.UnitTests.Domain.Wallets;

public class WalletTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();

    private static Wallet CreateWallet() => Wallet.Create(UserId).Value;

    private static Wallet CreateFrozenWallet()
    {
        var wallet = CreateWallet();
        wallet.Freeze();
        return wallet;
    }

    private static Wallet CreateClosedWallet()
    {
        var wallet = CreateWallet();
        wallet.Close();
        return wallet;
    }

    [Fact]
    public void Create_ValidUser_ReturnsActiveWallet()
    {
        var result = Wallet.Create(UserId);

        Assert.True(result.IsSuccess);
        Assert.NotEqual(Guid.Empty, result.Value.Id);
        Assert.Equal(UserId, result.Value.UserId);
        Assert.Equal(WalletStatus.Active, result.Value.Status);
        Assert.True(result.Value.CanTransact);
    }

    [Fact]
    public void Create_EmptyUserId_ReturnsInvalidUserError()
    {
        var result = Wallet.Create(Guid.Empty);

        Assert.True(result.IsFailure);
        Assert.Equal(WalletErrors.InvalidUser, result.Error);
    }

    [Fact]
    public void Freeze_ActiveWallet_FreezesAndBlocksTransactions()
    {
        var wallet = CreateWallet();

        var result = wallet.Freeze();

        Assert.True(result.IsSuccess);
        Assert.Equal(WalletStatus.Frozen, wallet.Status);
        Assert.False(wallet.CanTransact);
    }

    [Fact]
    public void Freeze_AlreadyFrozen_ReturnsAlreadyFrozenError()
    {
        var wallet = CreateFrozenWallet();

        var result = wallet.Freeze();

        Assert.True(result.IsFailure);
        Assert.Equal(WalletErrors.AlreadyFrozen, result.Error);
    }

    [Fact]
    public void Freeze_ClosedWallet_ReturnsClosedError()
    {
        var wallet = CreateClosedWallet();

        var result = wallet.Freeze();

        Assert.True(result.IsFailure);
        Assert.Equal(WalletErrors.Closed, result.Error);
        Assert.Equal(WalletStatus.Closed, wallet.Status);
    }

    [Fact]
    public void Unfreeze_FrozenWallet_ActivatesAndAllowsTransactions()
    {
        var wallet = CreateFrozenWallet();

        var result = wallet.Unfreeze();

        Assert.True(result.IsSuccess);
        Assert.Equal(WalletStatus.Active, wallet.Status);
        Assert.True(wallet.CanTransact);
    }

    [Fact]
    public void Unfreeze_ActiveWallet_ReturnsNotFrozenError()
    {
        var wallet = CreateWallet();

        var result = wallet.Unfreeze();

        Assert.True(result.IsFailure);
        Assert.Equal(WalletErrors.NotFrozen, result.Error);
    }

    [Fact]
    public void Unfreeze_ClosedWallet_ReturnsClosedError()
    {
        var wallet = CreateClosedWallet();

        var result = wallet.Unfreeze();

        Assert.True(result.IsFailure);
        Assert.Equal(WalletErrors.Closed, result.Error);
        Assert.Equal(WalletStatus.Closed, wallet.Status);
    }

    [Fact]
    public void Close_ActiveWallet_ClosesAndBlocksTransactions()
    {
        var wallet = CreateWallet();

        var result = wallet.Close();

        Assert.True(result.IsSuccess);
        Assert.Equal(WalletStatus.Closed, wallet.Status);
        Assert.False(wallet.CanTransact);
    }

    [Fact]
    public void Close_FrozenWallet_Closes()
    {
        var wallet = CreateFrozenWallet();

        var result = wallet.Close();

        Assert.True(result.IsSuccess);
        Assert.Equal(WalletStatus.Closed, wallet.Status);
    }

    [Fact]
    public void Close_AlreadyClosed_ReturnsAlreadyClosedError()
    {
        var wallet = CreateClosedWallet();

        var result = wallet.Close();

        Assert.True(result.IsFailure);
        Assert.Equal(WalletErrors.AlreadyClosed, result.Error);
    }
}
