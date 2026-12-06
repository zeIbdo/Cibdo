using Cibdo.Domain.Currencies;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cibdo.Infrastructure.Persistence.Configurations;

public sealed class CurrencyConfiguration : IEntityTypeConfiguration<Currency>
{
    public void Configure(EntityTypeBuilder<Currency> builder)
    {
        builder.ToTable("currencies", table =>
            table.HasCheckConstraint("ck_currencies_decimal_places", "decimal_places BETWEEN 0 AND 4"));

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .HasColumnName("code")
            .HasMaxLength(3)
            .IsFixedLength()
            .ValueGeneratedNever();

        builder.Ignore(c => c.Code);

        builder.HasData(
            new { Id = "AZN", DecimalPlaces = (short)2, IsActive = true },
            new { Id = "USD", DecimalPlaces = (short)2, IsActive = true },
            new { Id = "EUR", DecimalPlaces = (short)2, IsActive = true });
    }
}
