namespace Cibdo.Infrastructure.Persistence;

public static class SeedData
{
    public static readonly DateTimeOffset CreatedAt = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static readonly Guid StandardTierId = new("0193e2a0-0000-7000-8000-000000000001");
    public static readonly Guid VerifiedTierId = new("0193e2a0-0000-7000-8000-000000000002");

    public static readonly Guid CashAznAccountId = new("0193e2a0-0000-7000-8000-000000000101");
    public static readonly Guid CashUsdAccountId = new("0193e2a0-0000-7000-8000-000000000102");
    public static readonly Guid CashEurAccountId = new("0193e2a0-0000-7000-8000-000000000103");

    public static readonly Guid FraudLossAznAccountId = new("0193e2a0-0000-7000-8000-000000000201");
    public static readonly Guid FraudLossUsdAccountId = new("0193e2a0-0000-7000-8000-000000000202");
    public static readonly Guid FraudLossEurAccountId = new("0193e2a0-0000-7000-8000-000000000203");
}
