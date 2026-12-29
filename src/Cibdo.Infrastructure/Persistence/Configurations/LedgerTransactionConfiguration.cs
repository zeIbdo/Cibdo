using Cibdo.Domain.Currencies;
using Cibdo.Domain.Ledger;
using Cibdo.Domain.Users;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cibdo.Infrastructure.Persistence.Configurations;

public sealed class LedgerTransactionConfiguration : IEntityTypeConfiguration<LedgerTransaction>
{
    private const int MaxFailureCodeLength = 100;

    public void Configure(EntityTypeBuilder<LedgerTransaction> builder)
    {
        builder.ToTable("ledger_transactions", table =>
        {
            table.HasCheckConstraint("ck_ledger_transactions_amount_positive", "amount > 0");
            table.HasCheckConstraint("ck_ledger_transactions_type", SqlCheck.In<TransactionType>("type"));
            table.HasCheckConstraint("ck_ledger_transactions_status", SqlCheck.In<TransactionStatus>("status"));
        });

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();

        builder.Property(t => t.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);

        builder.Property(t => t.Currency).HasMaxLength(3).IsFixedLength();
        builder.HasOne<Currency>()
            .WithMany()
            .HasForeignKey(t => t.Currency)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(t => t.IdempotencyKey).HasMaxLength(LedgerTransaction.MaxIdempotencyKeyLength);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(t => t.InitiatedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(t => new { t.InitiatedBy, t.IdempotencyKey }).IsUnique();

        builder.Property(t => t.ProviderReference).HasMaxLength(LedgerTransaction.MaxProviderReferenceLength);
        builder.HasIndex(t => t.ProviderReference).IsUnique();

        builder.HasIndex(t => t.ReversesTransactionId).IsUnique();

        builder.HasOne<LedgerTransaction>()
            .WithMany()
            .HasForeignKey(t => t.ReversesTransactionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(t => t.FailureCode).HasMaxLength(MaxFailureCodeLength);

        builder.Property(t => t.Note).HasMaxLength(LedgerTransaction.MaxNoteLength);

        builder.HasMany(t => t.Entries)
            .WithOne()
            .HasForeignKey(e => e.TransactionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(t => t.Entries).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
