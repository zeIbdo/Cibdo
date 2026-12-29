using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Wallets.FreezeWallet;

public sealed record FreezeWalletCommand(Guid AdminId, Guid UserId, string Reason) : ICommand<Result>;
