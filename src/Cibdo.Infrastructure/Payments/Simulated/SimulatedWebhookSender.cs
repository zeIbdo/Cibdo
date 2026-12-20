using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

using Cibdo.Application.Abstractions.Payments;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cibdo.Infrastructure.Payments.Simulated;

public sealed partial class SimulatedWebhookSender : BackgroundService
{
    public const string HttpClientName = "SimulatedPaymentProvider";
    public const string WebhookIdHeader = "webhook-id";
    public const string WebhookTimestampHeader = "webhook-timestamp";
    public const string WebhookSignatureHeader = "webhook-signature";
    public const int MaxAttempts = 3;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

    private readonly SimulatedWebhookChannel _channel;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly PaymentProviderOptions _options;
    private readonly byte[] _key;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<SimulatedWebhookSender> _logger;

    public SimulatedWebhookSender(
        SimulatedWebhookChannel channel,
        IHttpClientFactory httpClientFactory,
        IOptions<PaymentProviderOptions> options,
        TimeProvider timeProvider,
        ILogger<SimulatedWebhookSender> logger)
    {
        ArgumentNullException.ThrowIfNull(options);

        _channel = channel;
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _timeProvider = timeProvider;
        _logger = logger;

        if (!WebhookSignature.TryDecodeSecret(_options.WebhookSecret, out _key))
        {
            throw new InvalidOperationException("PaymentProvider:WebhookSecret is not a valid webhook secret.");
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var payload in _channel.ReadAllAsync(stoppingToken))
        {
            await Task.Delay(_options.SimulatedDelay, _timeProvider, stoppingToken);
            await DeliverAsync(payload, stoppingToken);
        }
    }

    private async Task DeliverAsync(PaymentWebhookPayload payload, CancellationToken cancellationToken)
    {
        var webhookId = $"msg_{Guid.NewGuid():N}";
        var body = JsonSerializer.Serialize(payload, JsonOptions);
        var client = _httpClientFactory.CreateClient(HttpClientName);

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                using var request = CreateSignedRequest(webhookId, body);
                using var response = await client.SendAsync(request, cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    return;
                }

                LogDeliveryRejected(_logger, webhookId, attempt, (int)response.StatusCode);
            }
            catch (HttpRequestException exception)
            {
                LogDeliveryFailed(_logger, webhookId, attempt, exception);
            }
            catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
            {
                LogDeliveryFailed(_logger, webhookId, attempt, exception);
            }

            if (attempt < MaxAttempts)
            {
                await Task.Delay(RetryDelay, _timeProvider, cancellationToken);
            }
        }
    }

    private HttpRequestMessage CreateSignedRequest(string webhookId, string body)
    {
        var timestamp = _timeProvider.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);

        var request = new HttpRequestMessage(HttpMethod.Post, _options.WebhookUrl)
        {
            Content = new StringContent(body, Encoding.UTF8, new MediaTypeHeaderValue("application/json"))
        };
        request.Headers.Add(WebhookIdHeader, webhookId);
        request.Headers.Add(WebhookTimestampHeader, timestamp);
        request.Headers.Add(WebhookSignatureHeader, WebhookSignature.Sign(_key, webhookId, timestamp, body));

        return request;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Simulated webhook {WebhookId} was rejected on attempt {Attempt} with status {StatusCode}")]
    private static partial void LogDeliveryRejected(ILogger logger, string webhookId, int attempt, int statusCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Simulated webhook {WebhookId} could not be delivered on attempt {Attempt}")]
    private static partial void LogDeliveryFailed(ILogger logger, string webhookId, int attempt, Exception exception);
}
