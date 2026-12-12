using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Wallets.OpenAccount;

public sealed record OpenAccountCommand(Guid UserId, string Currency) : ICommand<Result<AccountResponse>>;
