using Cibdo.Domain.Accounts;
using Cibdo.Domain.Currencies;
using Cibdo.Domain.Ledger;
using Cibdo.Domain.Tiers;
using Cibdo.Domain.Users;
using Cibdo.Domain.Wallets;

using Microsoft.EntityFrameworkCore;

namespace Cibdo.Application.Abstractions.Data;

public interface IApplicationDbContext
{
    DbSet<Currency> Currencies { get; }
    DbSet<Tier> Tiers { get; }
    DbSet<User> Users { get; }
    DbSet<Wallet> Wallets { get; }
    DbSet<Account> Accounts { get; }
    DbSet<LedgerTransaction> LedgerTransactions { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
