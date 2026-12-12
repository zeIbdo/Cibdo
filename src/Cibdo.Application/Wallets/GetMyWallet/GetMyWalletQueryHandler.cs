using Cibdo.Domain.Common;
using Cibdo.Domain.Wallets;

using Mediator;

namespace Cibdo.Application.Wallets.GetMyWallet;

public sealed class GetMyWalletQueryHandler : IQueryHandler<GetMyWalletQuery, Result<WalletResponse>>
{
    private readonly IWalletQueries _walletQueries;

    public GetMyWalletQueryHandler(IWalletQueries walletQueries)
    {
        _walletQueries = walletQueries;
    }

    public async ValueTask<Result<WalletResponse>> Handle(GetMyWalletQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var wallet = await _walletQueries.GetByUserIdAsync(query.UserId, cancellationToken);
        if (wallet is null)
        {
            return WalletErrors.NotFound;
        }

        return wallet;
    }
}
