using Cibdo.Application.Abstractions.Data;
using Cibdo.Domain.Accounts;
using Cibdo.Domain.Common;
using Cibdo.Domain.Currencies;
using Cibdo.Domain.Wallets;

using Mediator;

namespace Cibdo.Application.Wallets.OpenAccount;

public sealed class OpenAccountCommandHandler : ICommandHandler<OpenAccountCommand, Result<AccountResponse>>
{
    private readonly IWalletRepository _walletRepository;
    private readonly ICurrencyRepository _currencyRepository;
    private readonly IAccountRepository _accountRepository;
    private readonly IUnitOfWork _unitOfWork;

    public OpenAccountCommandHandler(
        IWalletRepository walletRepository,
        ICurrencyRepository currencyRepository,
        IAccountRepository accountRepository,
        IUnitOfWork unitOfWork)
    {
        _walletRepository = walletRepository;
        _currencyRepository = currencyRepository;
        _accountRepository = accountRepository;
        _unitOfWork = unitOfWork;
    }

    public async ValueTask<Result<AccountResponse>> Handle(OpenAccountCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var wallet = await _walletRepository.GetByUserIdAsync(command.UserId, cancellationToken);
        if (wallet is null)
        {
            return WalletErrors.NotFound;
        }

        if (!wallet.CanTransact)
        {
            return WalletErrors.NotActive;
        }

        if (!CurrencyCodeRules.TryNormalize(command.Currency, out var code))
        {
            return CurrencyErrors.NotSupported;
        }

        var currency = await _currencyRepository.GetByCodeAsync(code, cancellationToken);
        if (currency is null || !currency.IsActive)
        {
            return CurrencyErrors.NotSupported;
        }

        if (await _accountRepository.ExistsAsync(wallet.Id, currency.Code, cancellationToken))
        {
            return AccountErrors.AlreadyExists;
        }

        var accountResult = Account.CreateForWallet(wallet.Id, currency.Code);
        if (accountResult.IsFailure)
        {
            return accountResult.Error;
        }

        var account = accountResult.Value;
        _accountRepository.Add(account);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            return AccountErrors.AlreadyExists;
        }

        return new AccountResponse(account.Id, account.Currency, account.Balance);
    }
}
