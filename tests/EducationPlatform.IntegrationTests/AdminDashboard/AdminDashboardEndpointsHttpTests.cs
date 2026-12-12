using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json.Nodes;
using EducationPlatform.Api.Endpoints.AdminDashboard;
using EducationPlatform.Api.Services;
using EducationPlatform.Application.AdminDashboard.Interfaces;
using EducationPlatform.Application.Common.Behaviors;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.UseCases.Commands.CreateCourse;
using EducationPlatform.Infrastructure.Persistence;
using EducationPlatform.Infrastructure.Persistence.Repositories;
using EducationPlatform.IntegrationTests.Catalog;
using EducationPlatform.IntegrationTests.Identity;
using FastEndpoints;
using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EducationPlatform.IntegrationTests.AdminDashboard;

/// <summary>028 FR-001, SC-004: the real endpoints over HTTP; a test scheme signs in the role in a header.</summary>
[Collection(PostgresCollection.Name)]
public sealed class AdminDashboardEndpointsHttpTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);

    private static readonly string[] Paths =
    [
        "/api/admin/dashboard/summary",
        "/api/admin/dashboard/course-enrollments",
        "/api/admin/dashboard/trend?timeZone=Europe/Chisinau"
    ];

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("Student", HttpStatusCode.Forbidden)]
    [InlineData("Teacher", HttpStatusCode.Forbidden)]
    [InlineData("Admin", HttpStatusCode.OK)]
    public Task OnlyAdminsGetTheFigures(string? role, HttpStatusCode expected) => RunAsync(async client =>
    {
        foreach (var path in Paths)
        {
            Assert.Equal(expected, (await SendAsync(client, role, path)).StatusCode);
        }
    });

    [Fact]
    public Task Trend_ReadsTheQueryString() => RunAsync(async client =>
    {
        var response = await SendAsync(
            client,
            "Admin",
            "/api/admin/dashboard/trend?range=Last12Months&timeZone=Europe%2FChisinau");

        var json = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        Assert.Equal("Last12Months", json["range"]!.GetValue<string>());
        Assert.Equal("Europe/Chisinau", json["timeZone"]!.GetValue<string>());
        Assert.Equal(12, json["periods"]!.AsArray().Count);
        Assert.Equal("2026-12-01", json["periods"]![11]!["periodStart"]!.GetValue<string>());
    });

    [Theory]
    [InlineData("")]
    [InlineData("?timeZone=Mars/Olympus_Mons")]
    [InlineData("?range=Last7Days&timeZone=UTC")]
    public Task Trend_InvalidInput_Returns400(string query) => RunAsync(async client =>
    {
        var response = await SendAsync(client, "Admin", "/api/admin/dashboard/trend" + query);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    });

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string? role, string path)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (role is not null)
        {
            request.Headers.Add(RoleHeaderHandler.Header, role);
        }

        return client.SendAsync(request);
    }

    private async Task RunAsync(Func<HttpClient, Task> test)
    {
        var connectionString = await fixture.CreateDatabaseAsync();

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<TimeProvider>(new TestClock(Now));
        builder.Services.AddDbContext<EducationPlatformDbContext>(options => options.UseNpgsql(connectionString));
        builder.Services.AddScoped<IAdminDashboardReadRepository, AdminDashboardReadRepository>();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<ICurrentUser, CurrentUser>();
        builder.Services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(CreateCourseCommand).Assembly);
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });
        builder.Services.AddValidatorsFromAssembly(typeof(CreateCourseCommand).Assembly);
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
        builder.Services.AddAuthentication(RoleHeaderHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, RoleHeaderHandler>(RoleHeaderHandler.SchemeName, null);
        builder.Services.AddAuthorizationBuilder()
            .AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
        builder.Services.AddFastEndpoints(options =>
            options.Filter = type => type.Namespace == typeof(GetDashboardSummaryEndpoint).Namespace);

        await using var app = builder.Build();
        app.UseExceptionHandler();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseFastEndpoints();
        await app.StartAsync();

        try
        {
            using var client = app.GetTestClient();
            await test(client);
        }
        finally
        {
            CatalogData.ClearPool(connectionString);
        }
    }

    private sealed class RoleHeaderHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public const string SchemeName = "Test";
        public const string Header = "X-Test-Role";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(Header, out var role))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var identity = new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
                    new Claim(ClaimTypes.Role, role.ToString())
                ],
                SchemeName);

            return Task.FromResult(AuthenticateResult.Success(
                new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
        }
    }
}
