using Cibdo.Domain.Common;

namespace Cibdo.Application.Abstractions.Idempotency;

public static class IdempotencyErrors
{
    public static readonly Error KeyMissing = Error.Validation(
        "Idempotency.KeyMissing",
        "The Idempotency-Key header is required for this request.");

    public static readonly Error KeyReused = Error.Unprocessable(
        "Idempotency.KeyReused",
        "This Idempotency-Key was already used for a different request.");
}
