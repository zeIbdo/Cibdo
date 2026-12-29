using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Wallets.UnfreezeWallet;

public sealed record UnfreezeWalletCommand(Guid AdminId, Guid UserId, string Reason) : ICommand<Result>;
