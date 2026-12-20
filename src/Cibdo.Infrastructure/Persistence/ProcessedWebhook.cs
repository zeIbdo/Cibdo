namespace Cibdo.Infrastructure.Persistence;

public sealed class ProcessedWebhook
{
    public const int MaxIdLength = 100;

    public string Id { get; private set; } = null!;

    public DateTimeOffset ReceivedAt { get; private set; }
}
