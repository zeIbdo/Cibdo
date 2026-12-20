using System.Text;
using System.Text.Json;

using Cibdo.Api.Extensions;
using Cibdo.Application.Abstractions.Payments;
using Cibdo.Application.Abstractions.Webhooks;
using Cibdo.Application.Payments;
using Cibdo.Application.Payments.ProcessWebhook;
using Cibdo.Domain.Common;

using Mediator;

using Microsoft.AspNetCore.Http.HttpResults;

namespace Cibdo.Api.Endpoints.Webhooks;

public static class WebhookEndpoints
{
    public const string WebhookIdHeader = "webhook-id";
    public const string WebhookTimestampHeader = "webhook-timestamp";
    public const string WebhookSignatureHeader = "webhook-signature";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static IEndpointRouteBuilder MapWebhookEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapPost("/api/webhooks/payment-provider", ReceivePaymentWebhookAsync)
            .WithTags("Webhooks")
            .WithName("ReceivePaymentWebhook")
            .AllowAnonymous()
            .DisableRateLimiting();

        return app;
    }

    private static async Task<Results<Ok, UnauthorizedHttpResult, ProblemHttpResult>> ReceivePaymentWebhookAsync(
        HttpRequest request,
        IWebhookSignatureVerifier verifier,
        ISender sender,
        CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(request.Body, Encoding.UTF8);
        var body = await reader.ReadToEndAsync(cancellationToken);

        var webhookId = request.Headers[WebhookIdHeader].ToString();
        var timestamp = request.Headers[WebhookTimestampHeader].ToString();
        var signature = request.Headers[WebhookSignatureHeader].ToString();

        if (!verifier.IsValid(webhookId, timestamp, signature, body))
        {
            return TypedResults.Unauthorized();
        }

        if (TryReadPayload(body) is not { Data: { } data } payload || string.IsNullOrWhiteSpace(payload.Type))
        {
            return Result.Failure(PaymentErrors.InvalidWebhookPayload).ToProblem();
        }

        var command = new ProcessPaymentWebhookCommand(webhookId, payload.Type, data.PaymentOrderId, data.ProviderReference, data.FailureCode);
        var result = await sender.Send(command, cancellationToken);

        return result.IsFailure ? result.ToProblem() : TypedResults.Ok();
    }

    private static PaymentWebhookPayload? TryReadPayload(string body)
    {
        try
        {
            return JsonSerializer.Deserialize<PaymentWebhookPayload>(body, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
