using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace EducationPlatform.Api.Services;

/// <summary>
/// 011 research R10: the anonymous unsubscribe endpoint allows 10 requests per minute per client IP
/// (fixed window). Rejections use the global 429 response from <see cref="IdentityRateLimiting"/>.
/// </summary>
/// <remarks>The client IP has the same proxy caveat as <see cref="CatalogRateLimiting"/>.</remarks>
public static class UnsubscribeRateLimiting
{
    public const string PolicyName = "unsubscribe";
    public const int PermitLimit = 10;

    public static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    /// <summary>Adds the policy to the rate limiter that <c>AddIdentityRateLimiting</c> registers.</summary>
    public static IServiceCollection AddUnsubscribeRateLimiting(this IServiceCollection services) =>
        services.Configure<RateLimiterOptions>(options =>
            options.AddPolicy(PolicyName, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    PartitionKey(httpContext),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = PermitLimit,
                        Window = Window,
                        QueueLimit = 0,
                        AutoReplenishment = true
                    })));

    public static string PartitionKey(HttpContext httpContext) =>
        $"unsubscribe|{httpContext.Connection.RemoteIpAddress}";
}
