using Cibdo.Application.Wallets;
using Cibdo.Domain.Common;
using Cibdo.Domain.Users;

using Mediator;

namespace Cibdo.Application.Users.FindUser;

public sealed class FindUserQueryHandler : IQueryHandler<FindUserQuery, Result<UserOverview>>
{
    private readonly IUserQueries _userQueries;
    private readonly IWalletQueries _walletQueries;

    public FindUserQueryHandler(IUserQueries userQueries, IWalletQueries walletQueries)
    {
        _userQueries = userQueries;
        _walletQueries = walletQueries;
    }

    public async ValueTask<Result<UserOverview>> Handle(FindUserQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var user = await _userQueries.FindByLoginAsync(query.Login.Trim().ToLowerInvariant(), cancellationToken);
        if (user is null)
        {
            return UserErrors.NotFound;
        }

        var wallet = await _walletQueries.GetByUserIdAsync(user.Id, cancellationToken);

        return user with { Wallet = wallet };
    }
}
