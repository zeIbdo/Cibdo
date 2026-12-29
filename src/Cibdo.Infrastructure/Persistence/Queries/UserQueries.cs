using Cibdo.Application.Users;
using Cibdo.Application.Users.FindUser;
using Cibdo.Domain.Users;

using Microsoft.EntityFrameworkCore;

namespace Cibdo.Infrastructure.Persistence.Queries;

public sealed class UserQueries : IUserQueries
{
    private readonly ApplicationDbContext _dbContext;

    public UserQueries(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> IsActiveAdminAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _dbContext.Users.AnyAsync(
            u => u.Id == userId && u.Role == UserRole.Admin && u.Status == UserStatus.Active,
            cancellationToken);

    public async Task<UserOverview?> FindByLoginAsync(string login, CancellationToken cancellationToken = default)
    {
        var row = await (
            from user in _dbContext.Users.AsNoTracking()
            join tier in _dbContext.Tiers on user.TierId equals tier.Id
            where user.Username == login || user.Email == login
            select new { User = user, Tier = tier.Name })
            .FirstOrDefaultAsync(cancellationToken);

        return row is null
            ? null
            : new UserOverview(
                row.User.Id,
                row.User.Username,
                row.User.Email,
                row.User.Phone,
                row.User.Role.ToString(),
                row.User.Status.ToString(),
                row.Tier,
                row.User.LockedUntil,
                row.User.CreatedAt,
                Wallet: null);
    }
}
