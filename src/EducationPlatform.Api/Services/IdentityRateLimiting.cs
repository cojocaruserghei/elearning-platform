using System.Globalization;
using System.Threading.RateLimiting;
using EducationPlatform.Api.Endpoints.Identity;
using Microsoft.AspNetCore.RateLimiting;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.Api.Services;

/// <summary>
/// 005 FR-003a: login, register and refresh each allow 10 requests per minute per client IP (fixed
/// window). Extra requests get 429 with <c>Retry-After</c>, except the Google sign-in steps, which redirect
/// to the sign-in page (023).
/// </summary>
/// <remarks>
/// The client IP is <see cref="ConnectionInfo.RemoteIpAddress"/>. Behind a reverse proxy it is the
/// proxy's address unless forwarded headers are configured.
/// </remarks>
public static class IdentityRateLimiting
{
    public const string PolicyName = "IdentityPerIp";
    public const int PermitLimit = 10;

    public static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    private const string GoogleSignInPathPrefix = "/api/identity/google";

    public static IServiceCollection AddIdentityRateLimiting(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(PolicyName, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    PartitionKey(httpContext),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = PermitLimit,
                        Window = Window,
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));

            options.OnRejected = WriteRejectionAsync;
        });

    /// <summary>One window per endpoint and client IP.</summary>
    public static string PartitionKey(HttpContext httpContext) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{httpContext.Request.Path.Value?.ToUpperInvariant()}|{httpContext.Connection.RemoteIpAddress}");

    private static async ValueTask WriteRejectionAsync(
        OnRejectedContext context,
        CancellationToken cancellationToken)
    {
        var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var metadata)
            ? metadata
            : Window;

        var response = context.HttpContext.Response;

        // 023 research R7: the Google steps are page navigations, where a JSON 429 would show as a raw
        // page. Send the browser back to the sign-in page with a message instead.
        if (context.HttpContext.Request.Path.StartsWithSegments(GoogleSignInPathPrefix, StringComparison.OrdinalIgnoreCase))
        {
            response.Redirect(GoogleSignInRedirects.Failure(null, GoogleSignInRedirects.Codes.RateLimited));
            return;
        }

        response.StatusCode = StatusCodes.Status429TooManyRequests;
        response.Headers.RetryAfter =
            Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

        await response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = StatusCodes.Status429TooManyRequests,
                Title = "Too many requests.",
                Detail = "Too many requests from this address. Wait and try again."
            },
            options: null,
            contentType: "application/problem+json",
            cancellationToken);
    }
}
