using System.Net;
using EducationPlatform.Api.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPlatform.IntegrationTests.Identity;

public sealed class IdentityRateLimitingTests
{
    // 005 FR-003a: 10 per minute per IP, for each endpoint on its own.
    [Fact]
    public async Task EleventhRequestInAMinute_Gets429WithRetryAfter_OtherEndpointsAreNotAffected()
    {
        await using var app = await StartAsync();
        using var client = app.GetTestClient();

        for (var request = 0; request < IdentityRateLimiting.PermitLimit; request++)
        {
            var allowed = await client.PostAsync("/api/identity/login", null);
            Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        }

        var rejected = await client.PostAsync("/api/identity/login", null);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.NotNull(rejected.Headers.RetryAfter?.Delta);
        Assert.True(rejected.Headers.RetryAfter.Delta > TimeSpan.Zero);
        Assert.Equal("application/problem+json", rejected.Content.Headers.ContentType?.MediaType);

        var otherEndpoint = await client.PostAsync("/api/identity/register", null);
        Assert.Equal(HttpStatusCode.OK, otherEndpoint.StatusCode);
    }

    private static async Task<WebApplication> StartAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddIdentityRateLimiting();

        var app = builder.Build();
        app.UseRateLimiter();
        app.MapPost("/api/identity/login", () => Results.Ok())
            .RequireRateLimiting(IdentityRateLimiting.PolicyName);
        app.MapPost("/api/identity/register", () => Results.Ok())
            .RequireRateLimiting(IdentityRateLimiting.PolicyName);

        await app.StartAsync();
        return app;
    }
}
