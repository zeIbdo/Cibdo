using Cibdo.Application.Abstractions.Authentication;
using Cibdo.Application.Abstractions.Data;
using Cibdo.Domain.Accounts;
using Cibdo.Domain.Common;
using Cibdo.Domain.Tiers;
using Cibdo.Domain.Users;
using Cibdo.Domain.Wallets;

using Mediator;

namespace Cibdo.Application.Users.Register;

public sealed class RegisterUserCommandHandler : ICommandHandler<RegisterUserCommand, Result<Guid>>
{
    private const string DefaultCurrency = "AZN";

    private readonly IUserRepository _userRepository;
    private readonly IWalletRepository _walletRepository;
    private readonly IAccountRepository _accountRepository;
    private readonly ITierRepository _tierRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _unitOfWork;

    public RegisterUserCommandHandler(
        IUserRepository userRepository,
        IWalletRepository walletRepository,
        IAccountRepository accountRepository,
        ITierRepository tierRepository,
        IPasswordHasher passwordHasher,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _walletRepository = walletRepository;
        _accountRepository = accountRepository;
        _tierRepository = tierRepository;
        _passwordHasher = passwordHasher;
        _unitOfWork = unitOfWork;
    }

    public async ValueTask<Result<Guid>> Handle(RegisterUserCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var tier = await _tierRepository.GetDefaultAsync(cancellationToken);
        var passwordHash = _passwordHasher.Hash(command.Password);

        var userResult = User.Create(command.Username, command.Email, passwordHash, tier.Id, command.Phone);
        if (userResult.IsFailure)
        {
            return userResult.Error;
        }

        var user = userResult.Value;

        var uniqueness = await EnsureUniqueAsync(user, cancellationToken);
        if (uniqueness.IsFailure)
        {
            return uniqueness.Error;
        }

        var walletResult = Wallet.Create(user.Id);
        if (walletResult.IsFailure)
        {
            return walletResult.Error;
        }

        var wallet = walletResult.Value;

        var accountResult = Account.CreateForWallet(wallet.Id, DefaultCurrency);
        if (accountResult.IsFailure)
        {
            return accountResult.Error;
        }

        _userRepository.Add(user);
        _walletRepository.Add(wallet);
        _accountRepository.Add(accountResult.Value);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            var recheck = await EnsureUniqueAsync(user, cancellationToken);
            if (recheck.IsFailure)
            {
                return recheck.Error;
            }

            throw;
        }

        return user.Id;
    }

    private async Task<Result> EnsureUniqueAsync(User user, CancellationToken cancellationToken)
    {
        if (await _userRepository.ExistsByUsernameAsync(user.Username, cancellationToken))
        {
            return UserErrors.UsernameTaken;
        }

        if (await _userRepository.ExistsByEmailAsync(user.Email, cancellationToken))
        {
            return UserErrors.EmailTaken;
        }

        if (user.Phone is not null && await _userRepository.ExistsByPhoneAsync(user.Phone, cancellationToken))
        {
            return UserErrors.PhoneTaken;
        }

        return Result.Success();
    }
}
