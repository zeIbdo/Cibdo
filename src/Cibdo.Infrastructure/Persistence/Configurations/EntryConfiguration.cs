using Cibdo.Domain.Accounts;
using Cibdo.Domain.Common;
using Cibdo.Domain.Ledger;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cibdo.Infrastructure.Persistence.Configurations;

public sealed class EntryConfiguration : IEntityTypeConfiguration<Entry>
{
    public void Configure(EntityTypeBuilder<Entry> builder)
    {
        builder.ToTable("entries", table =>
        {
            table.HasCheckConstraint("ck_entries_amount_positive", "amount > 0");
            table.HasCheckConstraint("ck_entries_direction", SqlCheck.In<EntryDirection>("direction"));
        });

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.Direction).HasConversion<string>().HasMaxLength(10);

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(e => e.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.AccountId, e.CreatedAt, e.Id });
    }
}
