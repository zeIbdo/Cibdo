using Cibdo.Domain.Audit;

namespace Cibdo.UnitTests.Domain.Audit;

public class AuditEntryTests
{
    private static readonly Guid AdminId = Guid.CreateVersion7();
    private static readonly Guid UserId = Guid.CreateVersion7();

    [Fact]
    public void Create_ValidInput_StoresTrimmedReason()
    {
        var entry = AuditEntry.Create(AdminId, AuditAction.WalletFrozen, UserId, "  Stolen account ").Value;

        Assert.Equal(AdminId, entry.AdminId);
        Assert.Equal(UserId, entry.TargetUserId);
        Assert.Equal(AuditAction.WalletFrozen, entry.Action);
        Assert.Equal("Stolen account", entry.Reason);
    }

    [Fact]
    public void Create_AdminIsTheTarget_ReturnsOwnAccount()
    {
        Assert.Equal(AuditErrors.OwnAccount, AuditEntry.Create(AdminId, AuditAction.TierChanged, AdminId, "Please").Error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyReason_ReturnsInvalidReason(string reason)
    {
        Assert.Equal(AuditErrors.InvalidReason, AuditEntry.Create(AdminId, AuditAction.WalletFrozen, UserId, reason).Error);
    }

    [Fact]
    public void Create_ReasonOver500Characters_ReturnsInvalidReason()
    {
        var reason = new string('r', AuditEntry.MaxReasonLength + 1);

        Assert.Equal(AuditErrors.InvalidReason, AuditEntry.Create(AdminId, AuditAction.WalletFrozen, UserId, reason).Error);
    }
}
