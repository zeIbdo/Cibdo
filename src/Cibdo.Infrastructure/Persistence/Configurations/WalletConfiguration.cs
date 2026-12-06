using Cibdo.Domain.Users;
using Cibdo.Domain.Wallets;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cibdo.Infrastructure.Persistence.Configurations;

public sealed class WalletConfiguration : IEntityTypeConfiguration<Wallet>
{
    public void Configure(EntityTypeBuilder<Wallet> builder)
    {
        builder.ToTable("wallets", table =>
            table.HasCheckConstraint("ck_wallets_status", SqlCheck.In<WalletStatus>("status")));

        builder.HasKey(w => w.Id);
        builder.Property(w => w.Id).ValueGeneratedNever();

        builder.HasOne<User>()
            .WithOne()
            .HasForeignKey<Wallet>(w => w.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(w => w.Status).HasConversion<string>().HasMaxLength(20);

        builder.Ignore(w => w.CanTransact);
    }
}
