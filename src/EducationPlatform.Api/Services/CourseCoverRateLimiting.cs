using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace EducationPlatform.Api.Services;

/// <summary>
/// 019 research R5: the public cover route allows 600 requests per minute per client IP (fixed window), apart
/// from the catalog's 60, so a page of covers doesn't use up the catalog's budget. Rejections use the global
/// 429 response from <see cref="IdentityRateLimiting"/>.
/// </summary>
/// <remarks>The client IP has the same reverse-proxy caveat as <see cref="CatalogRateLimiting"/>.</remarks>
public static class CourseCoverRateLimiting
{
    public const string PolicyName = "CourseCoverPerIp";
    public const int PermitLimit = 600;

    public static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    /// <summary>Adds the policy to the rate limiter that <c>AddIdentityRateLimiting</c> registers.</summary>
    public static IServiceCollection AddCourseCoverRateLimiting(this IServiceCollection services) =>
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
        $"course-cover|{httpContext.Connection.RemoteIpAddress}";
}
