using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Users.ChangeTier;

public sealed record ChangeTierCommand(Guid AdminId, Guid UserId, string Tier, string Reason) : ICommand<Result>;
