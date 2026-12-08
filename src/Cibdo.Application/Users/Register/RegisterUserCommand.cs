using Cibdo.Domain.Common;

using Mediator;

namespace Cibdo.Application.Users.Register;

public sealed record RegisterUserCommand(string Username, string Email, string Password, string? Phone) : ICommand<Result<Guid>>;
