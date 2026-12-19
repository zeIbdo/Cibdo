namespace Cibdo.Application.Abstractions.Webhooks;

public interface IWebhookSignatureVerifier
{
    bool IsValid(string? webhookId, string? timestamp, string? signature, string body);
}
