using Cibdo.Domain.RefreshTokens;
using Cibdo.Domain.Users;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cibdo.Infrastructure.Persistence.Configurations;

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens", table =>
            table.HasCheckConstraint("ck_refresh_tokens_expires_after_created", "expires_at > created_at"));

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(t => t.TokenHash).IsUnique();

        builder.HasIndex(t => t.FamilyId);

        builder.Property<uint>("Version").IsRowVersion();

        builder.HasOne<RefreshToken>()
            .WithOne()
            .HasForeignKey<RefreshToken>(t => t.ReplacedByTokenId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
