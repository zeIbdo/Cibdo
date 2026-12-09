using Cibdo.Domain.Common;
using Cibdo.Domain.RefreshTokens;

using Mediator;

namespace Cibdo.Application.Authentication.LogoutAll;

public sealed class LogoutAllCommandHandler : ICommandHandler<LogoutAllCommand, Result>
{
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly TimeProvider _timeProvider;

    public LogoutAllCommandHandler(IRefreshTokenRepository refreshTokenRepository, TimeProvider timeProvider)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _timeProvider = timeProvider;
    }

    public async ValueTask<Result> Handle(LogoutAllCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        await _refreshTokenRepository.RevokeAllForUserAsync(command.UserId, _timeProvider.GetUtcNow(), cancellationToken);

        return Result.Success();
    }
}
