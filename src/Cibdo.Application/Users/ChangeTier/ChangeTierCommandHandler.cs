using Cibdo.Application.Abstractions.Data;
using Cibdo.Domain.Audit;
using Cibdo.Domain.Common;
using Cibdo.Domain.Tiers;
using Cibdo.Domain.Users;

using Mediator;

namespace Cibdo.Application.Users.ChangeTier;

public sealed class ChangeTierCommandHandler : ICommandHandler<ChangeTierCommand, Result>
{
    private readonly IUserRepository _userRepository;
    private readonly ITierRepository _tierRepository;
    private readonly IAuditEntryRepository _auditEntryRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ChangeTierCommandHandler(
        IUserRepository userRepository,
        ITierRepository tierRepository,
        IAuditEntryRepository auditEntryRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _tierRepository = tierRepository;
        _auditEntryRepository = auditEntryRepository;
        _unitOfWork = unitOfWork;
    }

    public async ValueTask<Result> Handle(ChangeTierCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var user = await _userRepository.GetByIdAsync(command.UserId, cancellationToken);
        if (user is null)
        {
            return UserErrors.NotFound;
        }

        var newTier = await _tierRepository.GetByNameAsync(command.Tier.Trim(), cancellationToken);
        if (newTier is null)
        {
            return TierErrors.NotFound;
        }

        var oldTier = await _tierRepository.GetByIdAsync(user.TierId, cancellationToken)
            ?? throw new InvalidOperationException($"User {user.Id} has an unknown tier.");

        var changeResult = user.ChangeTier(newTier.Id);
        if (changeResult.IsFailure)
        {
            return changeResult.Error;
        }

        var auditResult = AuditEntry.Create(
            command.AdminId,
            AuditAction.TierChanged,
            user.Id,
            command.Reason,
            details: $"{oldTier.Name} -> {newTier.Name}");
        if (auditResult.IsFailure)
        {
            return auditResult.Error;
        }

        _auditEntryRepository.Add(auditResult.Value);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
