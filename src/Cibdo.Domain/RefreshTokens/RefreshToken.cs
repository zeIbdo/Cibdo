using Cibdo.Domain.Common;

namespace Cibdo.Domain.RefreshTokens;

public sealed class RefreshToken : Entity<Guid>, IHasCreatedAt
{
    public static readonly TimeSpan ReuseGracePeriod = TimeSpan.FromSeconds(30);

    public Guid UserId { get; private set; }

    public string TokenHash { get; private set; }

    public Guid FamilyId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset? UsedAt { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    public Guid? ReplacedByTokenId { get; private set; }

    private RefreshToken()
    {
        TokenHash = null!;
    }

    private RefreshToken(Guid id, Guid userId, string tokenHash, Guid familyId, DateTimeOffset expiresAt)
        : base(id)
    {
        UserId = userId;
        TokenHash = tokenHash;
        FamilyId = familyId;
        ExpiresAt = expiresAt;
    }

    public static Result<RefreshToken> Create(Guid userId, string tokenHash, DateTimeOffset now, TimeSpan lifetime) =>
        Create(userId, tokenHash, Guid.CreateVersion7(), now, lifetime);

    public bool IsActive(DateTimeOffset now) => UsedAt is null && RevokedAt is null && ExpiresAt > now;

    public bool IsWithinReuseGracePeriod(DateTimeOffset now) => UsedAt is not null && now - UsedAt < ReuseGracePeriod;

    public Result<RefreshToken> Rotate(string newTokenHash, DateTimeOffset now, TimeSpan lifetime)
    {
        if (!IsActive(now))
        {
            return RefreshTokenErrors.NotActive;
        }

        var successor = Create(UserId, newTokenHash, FamilyId, now, lifetime);
        if (successor.IsFailure)
        {
            return successor.Error;
        }

        UsedAt = now;
        ReplacedByTokenId = successor.Value.Id;
        return successor;
    }

    public void Revoke(DateTimeOffset now)
    {
        RevokedAt ??= now;
    }

    private static Result<RefreshToken> Create(Guid userId, string tokenHash, Guid familyId, DateTimeOffset now, TimeSpan lifetime)
    {
        if (userId == Guid.Empty)
        {
            return RefreshTokenErrors.InvalidUser;
        }

        if (string.IsNullOrWhiteSpace(tokenHash))
        {
            return RefreshTokenErrors.InvalidTokenHash;
        }

        if (lifetime <= TimeSpan.Zero)
        {
            return RefreshTokenErrors.InvalidLifetime;
        }

        return new RefreshToken(Guid.CreateVersion7(), userId, tokenHash, familyId, now + lifetime);
    }
}
