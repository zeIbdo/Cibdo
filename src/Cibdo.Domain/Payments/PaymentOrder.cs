using Cibdo.Domain.Common;

namespace Cibdo.Domain.Payments;

public sealed class PaymentOrder : Entity<Guid>, IHasTimestamps
{
    public const int MaxIdempotencyKeyLength = 100;
    public const int MaxProviderReferenceLength = 100;
    public const int MaxFailureCodeLength = 100;

    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }
    public Guid UserId { get; private set; }
    public PaymentOrderType Type { get; private set; }
    public PaymentOrderStatus Status { get; private set; }
    public string Currency { get; private set; }
    public long Amount { get; private set; }
    public string IdempotencyKey { get; private set; }
    public string? ProviderReference { get; private set; }
    public Guid? LedgerTransactionId { get; private set; }
    public string? FailureCode { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public bool IsFinished => Status != PaymentOrderStatus.Pending;

    private PaymentOrder()
    {
        Currency = null!;
        IdempotencyKey = null!;
    }

    private PaymentOrder(Guid id, Guid userId, PaymentOrderType type, Money amount, string idempotencyKey) : base(id)
    {
        UserId = userId;
        Type = type;
        Status = PaymentOrderStatus.Pending;
        Currency = amount.Currency;
        Amount = amount.Amount;
        IdempotencyKey = idempotencyKey;
    }

    public static Result<PaymentOrder> CreateDeposit(Guid userId, Money amount, string idempotencyKey)
    {
        ArgumentNullException.ThrowIfNull(amount);

        if (userId == Guid.Empty)
        {
            return PaymentOrderErrors.InvalidUser;
        }

        if (amount.Amount <= 0)
        {
            return PaymentOrderErrors.InvalidAmount;
        }

        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > MaxIdempotencyKeyLength)
        {
            return PaymentOrderErrors.InvalidIdempotencyKey;
        }

        return new PaymentOrder(Guid.CreateVersion7(), userId, PaymentOrderType.Deposit, amount, idempotencyKey);
    }

    public static Result<PaymentOrder> CreateWithdrawal(Guid userId, Money amount, string idempotencyKey, Guid ledgerTransactionId)
    {
        ArgumentNullException.ThrowIfNull(amount);

        if (userId == Guid.Empty)
        {
            return PaymentOrderErrors.InvalidUser;
        }

        if (amount.Amount <= 0)
        {
            return PaymentOrderErrors.InvalidAmount;
        }

        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > MaxIdempotencyKeyLength)
        {
            return PaymentOrderErrors.InvalidIdempotencyKey;
        }

        if (ledgerTransactionId == Guid.Empty)
        {
            return PaymentOrderErrors.InvalidLedgerTransaction;
        }

        return new PaymentOrder(Guid.CreateVersion7(), userId, PaymentOrderType.Withdrawal, amount, idempotencyKey)
        {
            LedgerTransactionId = ledgerTransactionId
        };
    }

    public Result AttachProviderReference(string providerReference)
    {
        if (string.IsNullOrWhiteSpace(providerReference) || providerReference.Length > MaxProviderReferenceLength)
        {
            return PaymentOrderErrors.InvalidProviderReference;
        }

        if (ProviderReference is not null && ProviderReference != providerReference)
        {
            return PaymentOrderErrors.ProviderReferenceAlreadySet;
        }

        ProviderReference = providerReference;
        return Result.Success();
    }

    public Result MarkSucceeded(Guid ledgerTransactionId, DateTimeOffset now)
    {
        if (IsFinished)
        {
            return PaymentOrderErrors.NotPending;
        }
        if (ledgerTransactionId == Guid.Empty)
        {
            return PaymentOrderErrors.InvalidLedgerTransaction;
        }
        Status = PaymentOrderStatus.Succeeded;
        LedgerTransactionId = ledgerTransactionId;
        CompletedAt = now;
        return Result.Success();
    }

    public Result MarkFailed(string failureCode, DateTimeOffset now)
    {
        if (IsFinished)
        {
            return PaymentOrderErrors.NotPending;
        }
        if (string.IsNullOrWhiteSpace(failureCode) || failureCode.Length > MaxFailureCodeLength)
        {
            return PaymentOrderErrors.InvalidFailureCode;
        }
        Status = PaymentOrderStatus.Failed;
        FailureCode = failureCode;
        CompletedAt = now;
        return Result.Success();
    }
}
