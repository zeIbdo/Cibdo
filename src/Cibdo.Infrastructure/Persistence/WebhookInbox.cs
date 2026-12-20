using Cibdo.Application.Abstractions.Webhooks;

using Microsoft.EntityFrameworkCore;

namespace Cibdo.Infrastructure.Persistence;

public sealed class WebhookInbox : IWebhookInbox
{
    private readonly ApplicationDbContext _dbContext;

    public WebhookInbox(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> TryRecordAsync(string webhookId, DateTimeOffset receivedAt, CancellationToken cancellationToken = default)
    {
        var inserted = await _dbContext.Database.ExecuteSqlAsync(
            $"INSERT INTO processed_webhooks (id, received_at) VALUES ({webhookId}, {receivedAt}) ON CONFLICT (id) DO NOTHING",
            cancellationToken);

        return inserted == 1;
    }
}
