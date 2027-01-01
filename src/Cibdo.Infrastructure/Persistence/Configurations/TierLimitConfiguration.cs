using Cibdo.Domain.Currencies;
using Cibdo.Domain.Tiers;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cibdo.Infrastructure.Persistence.Configurations;

public sealed class TierLimitConfiguration : IEntityTypeConfiguration<TierLimit>
{
    public void Configure(EntityTypeBuilder<TierLimit> builder)
    {
        builder.ToTable("tier_limits", table =>
        {
            table.HasCheckConstraint("ck_tier_limits_max_per_transfer_positive", "max_per_transfer > 0");
            table.HasCheckConstraint("ck_tier_limits_daily_max_positive", "daily_max > 0");
            table.HasCheckConstraint("ck_tier_limits_max_per_transfer_within_daily", "max_per_transfer <= daily_max");
        });

        builder.HasKey(l => new { l.TierId, l.Currency });

        builder.Property(l => l.Currency).HasMaxLength(3).IsFixedLength();

        builder.HasOne<Currency>()
            .WithMany()
            .HasForeignKey(l => l.Currency)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasData(
            new { TierId = SeedData.StandardTierId, Currency = "AZN", MaxPerTransfer = 100_000L, DailyMax = 500_000L },
            new { TierId = SeedData.StandardTierId, Currency = "USD", MaxPerTransfer = 100_000L, DailyMax = 500_000L },
            new { TierId = SeedData.StandardTierId, Currency = "EUR", MaxPerTransfer = 100_000L, DailyMax = 500_000L },
            new { TierId = SeedData.VerifiedTierId, Currency = "AZN", MaxPerTransfer = 500_000L, DailyMax = 2_500_000L },
            new { TierId = SeedData.VerifiedTierId, Currency = "USD", MaxPerTransfer = 500_000L, DailyMax = 2_500_000L },
            new { TierId = SeedData.VerifiedTierId, Currency = "EUR", MaxPerTransfer = 500_000L, DailyMax = 2_500_000L });
    }
}
