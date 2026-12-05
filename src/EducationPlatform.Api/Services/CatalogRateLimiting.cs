using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace EducationPlatform.Api.Services;

/// <summary>
/// 006 FR-008: the public catalog allows 60 requests per minute per client IP (fixed window). The list
/// and details endpoints share one budget. Rejections use the global 429 response from
/// <see cref="IdentityRateLimiting"/>.
/// </summary>
/// <remarks>
/// The client IP is <see cref="ConnectionInfo.RemoteIpAddress"/>. Behind a reverse proxy it is the
/// proxy's address unless forwarded headers are configured (005 Known Gap 16).
/// </remarks>
public static class CatalogRateLimiting
{
    public const string PolicyName = "CatalogPerIp";
    public const int PermitLimit = 60;

    public static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    /// <summary>Adds the policy to the rate limiter that <c>AddIdentityRateLimiting</c> registers.</summary>
    public static IServiceCollection AddCatalogRateLimiting(this IServiceCollection services) =>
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

    /// <summary>One window per client IP for the whole catalog.</summary>
    public static string PartitionKey(HttpContext httpContext) =>
        $"catalog|{httpContext.Connection.RemoteIpAddress}";
}
