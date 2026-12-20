namespace Cibdo.Application.Abstractions.Webhooks;

public interface IWebhookInbox
{
    Task<bool> TryRecordAsync(string webhookId, DateTimeOffset receivedAt, CancellationToken cancellationToken = default);
}
