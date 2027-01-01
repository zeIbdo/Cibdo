using Cibdo.Domain.Tiers;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cibdo.Infrastructure.Persistence.Configurations;

public sealed class TierConfiguration : IEntityTypeConfiguration<Tier>
{
    public void Configure(EntityTypeBuilder<Tier> builder)
    {
        builder.ToTable("tiers");

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();

        builder.Property(t => t.Name).HasMaxLength(Tier.MaxNameLength);
        builder.HasIndex(t => t.Name).IsUnique();

        builder.HasMany(t => t.Limits)
            .WithOne()
            .HasForeignKey(l => l.TierId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(t => t.Limits).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasData(
            new { Id = SeedData.StandardTierId, Name = "Standard" },
            new { Id = SeedData.VerifiedTierId, Name = "Verified" });
    }
}
