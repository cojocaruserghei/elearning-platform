using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace EducationPlatform.Api.Services;

/// <summary>
/// Spec 008 research R10: the anonymous invitation preview allows 30 requests per minute per client IP
/// (fixed window), so tokens can't be guessed at speed. Rejections use the global 429 response, with
/// <c>Retry-After</c>, from <see cref="IdentityRateLimiting"/>.
/// </summary>
/// <remarks>The client IP has the same reverse-proxy caveat as <see cref="CatalogRateLimiting"/>.</remarks>
public static class InvitationRateLimiting
{
    public const string PolicyName = "InvitationPreviewPerIp";
    public const int PermitLimit = 30;

    public static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    /// <summary>Adds the policy to the rate limiter that <c>AddIdentityRateLimiting</c> registers.</summary>
    public static IServiceCollection AddInvitationRateLimiting(this IServiceCollection services) =>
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

    /// <summary>One window per client IP.</summary>
    public static string PartitionKey(HttpContext httpContext) =>
        $"invitation|{httpContext.Connection.RemoteIpAddress}";
}
