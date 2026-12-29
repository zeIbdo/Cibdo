using System.Globalization;
using System.Threading.RateLimiting;

using Microsoft.AspNetCore.RateLimiting;

namespace Cibdo.Api.Extensions;

public static class RateLimitingExtensions
{
    public const string AuthStrictPolicy = "auth-strict";
    public const string AuthPolicy = "auth";
    public const string MoneyPolicy = "money";

    private const int GlobalPermitsPerMinute = 100;
    private const int AuthStrictPermitsPerMinute = 10;
    private const int AuthPermitsPerMinute = 30;
    private const int MoneyPermitsPerMinute = 30;

    private static readonly TimeSpan WindowLength = TimeSpan.FromMinutes(1);

    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = WriteRejectionAsync;

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                PerClientIp(context, GlobalPermitsPerMinute));

            options.AddPolicy(AuthStrictPolicy, context => PerClientIp(context, AuthStrictPermitsPerMinute));
            options.AddPolicy(AuthPolicy, context => PerClientIp(context, AuthPermitsPerMinute));
            options.AddPolicy(MoneyPolicy, context => PerUser(context, MoneyPermitsPerMinute));
        });

        return services;
    }

    private static RateLimitPartition<string> PerClientIp(HttpContext context, int permitsPerMinute) =>
        SlidingWindow(context.Connection.RemoteIpAddress?.ToString() ?? "unknown", permitsPerMinute);

    private static RateLimitPartition<string> PerUser(HttpContext context, int permitsPerMinute)
    {
        var userId = context.User.GetUserId();
        if (userId is null)
        {
            return PerClientIp(context, permitsPerMinute);
        }
        return SlidingWindow(userId.Value.ToString(), permitsPerMinute);
    }

    private static RateLimitPartition<string> SlidingWindow(string partitionKey, int permitsPerMinute) =>
        RateLimitPartition.GetSlidingWindowLimiter(
            partitionKey,
            _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = permitsPerMinute,
                Window = WindowLength,
                SegmentsPerWindow = 6,
                QueueLimit = 0
            });

    private static async ValueTask WriteRejectionAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var limiterRetryAfter)
            ? limiterRetryAfter
            : WindowLength;

        context.HttpContext.Response.Headers.RetryAfter =
            ((long)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

        var problem = TypedResults.Problem(
            detail: "Too many requests. Try again later.",
            statusCode: StatusCodes.Status429TooManyRequests,
            title: "Too Many Requests",
            extensions: new Dictionary<string, object?> { ["code"] = "RateLimit.Exceeded" });

        await problem.ExecuteAsync(context.HttpContext);
    }
}
