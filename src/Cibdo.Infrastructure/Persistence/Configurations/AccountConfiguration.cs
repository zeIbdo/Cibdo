using Cibdo.Domain.Accounts;
using Cibdo.Domain.Currencies;
using Cibdo.Domain.Wallets;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cibdo.Infrastructure.Persistence.Configurations;

public sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("accounts", table =>
        {
            table.HasCheckConstraint("ck_accounts_balance_non_negative", "balance >= 0");

            table.HasCheckConstraint("ck_accounts_wallet_or_code", "(wallet_id IS NULL) <> (code IS NULL)");

            table.HasCheckConstraint("ck_accounts_normal_balance", SqlCheck.In<NormalBalance>("normal_balance"));
        });

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();

        builder.HasOne<Wallet>()
            .WithMany()
            .HasForeignKey(a => a.WalletId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(a => a.Code).HasMaxLength(Account.MaxCodeLength);
        builder.HasIndex(a => a.Code).IsUnique();

        builder.Property(a => a.Currency).HasMaxLength(3).IsFixedLength();
        builder.HasOne<Currency>()
            .WithMany()
            .HasForeignKey(a => a.Currency)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => new { a.WalletId, a.Currency }).IsUnique();

        builder.Property(a => a.NormalBalance).HasConversion<string>().HasMaxLength(10);

        builder.Ignore(a => a.IsSystem);

        builder.HasData(
            SystemAccount(SeedData.CashAznAccountId, "cash", "AZN"),
            SystemAccount(SeedData.CashUsdAccountId, "cash", "USD"),
            SystemAccount(SeedData.CashEurAccountId, "cash", "EUR"),
            SystemAccount(SeedData.FraudLossAznAccountId, "fraud-loss", "AZN"),
            SystemAccount(SeedData.FraudLossUsdAccountId, "fraud-loss", "USD"),
            SystemAccount(SeedData.FraudLossEurAccountId, "fraud-loss", "EUR"));
    }

    private static object SystemAccount(Guid id, string purpose, string currency) => new
    {
        Id = id,
        WalletId = (Guid?)null,
        Code = $"{purpose}-{currency}",
        Currency = currency,
        NormalBalance = NormalBalance.Debit,
        Balance = 0L,
        CreatedAt = SeedData.CreatedAt,
        UpdatedAt = (DateTimeOffset?)null,
    };
}
