using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Wallets.GetMyWallet;

public sealed record GetMyWalletQuery(Guid UserId) : IQuery<Result<WalletResponse>>;
