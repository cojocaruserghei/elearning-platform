using System.Net;
using System.Text.Json.Nodes;
using EducationPlatform.Api.Endpoints.Notifications;
using EducationPlatform.Api.Services;
using EducationPlatform.Application.Common.Behaviors;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.UseCases.Commands.Unsubscribe;
using EducationPlatform.Infrastructure.Email;
using EducationPlatform.Infrastructure.Notifications;
using EducationPlatform.Infrastructure.Persistence;
using EducationPlatform.IntegrationTests.Identity;
using FastEndpoints;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPlatform.IntegrationTests.Notifications;

/// <summary>
/// The real unsubscribe endpoint over HTTP on PostgreSQL (US4, FR-006, research R9, R10): anonymous,
/// the one-click form body, tampered tokens and the per-IP limit.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class UnsubscribeTests(PostgresFixture fixture)
{
    private const string TestIpHeader = "X-Test-Client-Ip";

    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task OneClickPost_WithTheFormBody_TurnsEmailOff_WithoutLoggingIn()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var user = await NotificationSeed.UserAsync(connectionString, "Ana");
        await using var app = await StartAsync(connectionString);
        using var client = app.GetTestClient();

        var response = await client.SendAsync(Post(LinksFor(app, user.Id).OneClickUrl.PathAndQuery, oneClickBody: true));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await using var check = PostgresFixture.CreateDbContext(connectionString);
        var row = await check.NotificationPreferences.SingleAsync();
        Assert.Equal(user.Id, row.UserId);
        Assert.False(row.EmailNotificationsEnabled);
        Assert.Equal(Now, row.UpdatedAt);

        // Again (an already-off user) is still 204.
        var again = await client.SendAsync(Post(LinksFor(app, user.Id).OneClickUrl.PathAndQuery, oneClickBody: false));
        Assert.Equal(HttpStatusCode.NoContent, again.StatusCode);
    }

    [Fact]
    public async Task TamperedToken_Is400WithTheOneProblem_AndChangesNothing()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var user = await NotificationSeed.UserAsync(connectionString, "Ana");
        await using var app = await StartAsync(connectionString);
        using var client = app.GetTestClient();

        var path = LinksFor(app, user.Id).OneClickUrl.PathAndQuery;
        // A middle character: the last base64 character can carry unused bits.
        var at = path.IndexOf("token=", StringComparison.Ordinal) + "token=".Length + 10;
        var tampered = path[..at] + (path[at] == 'A' ? 'B' : 'A') + path[(at + 1)..];

        foreach (var target in new[] { tampered, "/api/notifications/unsubscribe", "/api/notifications/unsubscribe?token=x" })
        {
            var response = await client.SendAsync(Post(target, oneClickBody: true));

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var problem = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
            Assert.Equal(UnsubscribeEndpoint.InvalidLinkTitle, problem["title"]!.GetValue<string>());
        }

        await using var check = PostgresFixture.CreateDbContext(connectionString);
        Assert.Equal(0, await check.NotificationPreferences.CountAsync());
    }

    [Fact]
    public async Task EleventhRequestInAMinuteFromOneIp_Gets429()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var app = await StartAsync(connectionString);
        using var client = app.GetTestClient();

        for (var i = 0; i < UnsubscribeRateLimiting.PermitLimit; i++)
        {
            var allowed = await client.SendAsync(Post("/api/notifications/unsubscribe?token=x", oneClickBody: false, ip: "10.0.0.7"));
            Assert.Equal(HttpStatusCode.BadRequest, allowed.StatusCode);
        }

        var rejected = await client.SendAsync(Post("/api/notifications/unsubscribe?token=x", oneClickBody: false, ip: "10.0.0.7"));
        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);

        var otherIp = await client.SendAsync(Post("/api/notifications/unsubscribe?token=x", oneClickBody: false, ip: "10.0.0.8"));
        Assert.Equal(HttpStatusCode.BadRequest, otherIp.StatusCode);
    }

    private static UnsubscribeLinks LinksFor(WebApplication app, Guid userId)
    {
        using var scope = app.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<IUnsubscribeLinks>().For(userId);
    }

    private static HttpRequestMessage Post(string pathAndQuery, bool oneClickBody, string ip = "10.0.0.1")
    {
        var request = new HttpRequestMessage(HttpMethod.Post, pathAndQuery)
        {
            Content = oneClickBody
                ? new FormUrlEncodedContent([new KeyValuePair<string, string>("List-Unsubscribe", "One-Click")])
                : null
        };
        request.Headers.Add(TestIpHeader, ip);
        return request;
    }

    private static async Task<WebApplication> StartAsync(string connectionString)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Environment.EnvironmentName = "Development";
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Email:PublicBaseUrl"] = "http://localhost:5173",
            ["Notifications:ApiPublicBaseUrl"] = "http://localhost:5253",
            ["Notifications:Unsubscribe:Keys:0:Id"] = "1",
            ["Notifications:Unsubscribe:Keys:0:Secret"] = NotificationTestHost.TestKey,
        });

        builder.Services.AddSingleton<TimeProvider>(new TestClock(Now));
        builder.Services.AddDbContext<EducationPlatformDbContext>(options => options.UseNpgsql(connectionString));
        builder.Services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<EducationPlatformDbContext>());
        builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("Email"));
        builder.Services.AddNotifications(builder.Configuration);
        builder.Services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(UnsubscribeCommand).Assembly);
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });
        builder.Services.AddValidatorsFromAssembly(typeof(UnsubscribeCommand).Assembly);
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
        builder.Services.AddIdentityRateLimiting();
        builder.Services.AddUnsubscribeRateLimiting();
        builder.Services.AddAuthentication(IdentityConstants.BearerScheme)
            .AddBearerToken(IdentityConstants.BearerScheme);
        builder.Services.AddAuthorization();
        builder.Services.AddFastEndpoints(options =>
            options.Filter = type => type == typeof(UnsubscribeEndpoint));

        var app = builder.Build();

        app.UseExceptionHandler();
        app.Use((context, next) =>
        {
            if (context.Request.Headers.TryGetValue(TestIpHeader, out var ip))
            {
                context.Connection.RemoteIpAddress = IPAddress.Parse(ip.ToString());
            }

            return next(context);
        });
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseFastEndpoints();

        await app.StartAsync();
        return app;
    }
}
