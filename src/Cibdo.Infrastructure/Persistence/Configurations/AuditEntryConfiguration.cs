using Cibdo.Domain.Audit;
using Cibdo.Domain.Ledger;
using Cibdo.Domain.Users;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cibdo.Infrastructure.Persistence.Configurations;

public sealed class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.ToTable("audit_entries", table =>
            table.HasCheckConstraint("ck_audit_entries_action", SqlCheck.In<AuditAction>("action")));

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.Action).HasConversion<string>().HasMaxLength(50);
        builder.Property(e => e.Reason).HasMaxLength(AuditEntry.MaxReasonLength);
        builder.Property(e => e.Details).HasMaxLength(AuditEntry.MaxDetailsLength);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(e => e.AdminId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(e => e.TargetUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<LedgerTransaction>()
            .WithMany()
            .HasForeignKey(e => e.LedgerTransactionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.TargetUserId, e.CreatedAt });
    }
}
