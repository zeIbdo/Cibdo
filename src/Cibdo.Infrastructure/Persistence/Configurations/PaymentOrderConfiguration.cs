using Cibdo.Domain.Currencies;
using Cibdo.Domain.Ledger;
using Cibdo.Domain.Payments;
using Cibdo.Domain.Users;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cibdo.Infrastructure.Persistence.Configurations;

public sealed class PaymentOrderConfiguration : IEntityTypeConfiguration<PaymentOrder>
{
    public void Configure(EntityTypeBuilder<PaymentOrder> builder)
    {
        builder.ToTable("payment_orders", table =>
        {
            table.HasCheckConstraint("ck_payment_orders_amount_positive", "amount > 0");
            table.HasCheckConstraint("ck_payment_orders_type", SqlCheck.In<PaymentOrderType>("type"));
            table.HasCheckConstraint("ck_payment_orders_status", SqlCheck.In<PaymentOrderStatus>("status"));
        });

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(o => o.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(o => o.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);

        builder.Property(o => o.Currency).HasMaxLength(3).IsFixedLength();
        builder.HasOne<Currency>()
            .WithMany()
            .HasForeignKey(o => o.Currency)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(o => o.IdempotencyKey).HasMaxLength(PaymentOrder.MaxIdempotencyKeyLength);
        builder.HasIndex(o => new { o.UserId, o.IdempotencyKey }).IsUnique();

        builder.Property(o => o.ProviderReference).HasMaxLength(PaymentOrder.MaxProviderReferenceLength);
        builder.HasIndex(o => o.ProviderReference).IsUnique();

        builder.HasOne<LedgerTransaction>()
            .WithMany()
            .HasForeignKey(o => o.LedgerTransactionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(o => o.FailureCode).HasMaxLength(PaymentOrder.MaxFailureCodeLength);

        builder.Ignore(o => o.IsFinished);
    }
}
