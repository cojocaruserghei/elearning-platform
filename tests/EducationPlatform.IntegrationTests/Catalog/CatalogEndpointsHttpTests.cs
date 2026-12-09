using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using EducationPlatform.Api.Endpoints.Catalog;
using EducationPlatform.Api.Services;
using EducationPlatform.Application.Catalog.Interfaces;
using EducationPlatform.Application.Courses.UseCases.Commands.CreateCourse;
using EducationPlatform.Application.Common.Behaviors;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Persistence;
using EducationPlatform.Infrastructure.Persistence.Repositories;
using EducationPlatform.IntegrationTests.Identity;
using FastEndpoints;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static EducationPlatform.IntegrationTests.Catalog.CatalogData;

namespace EducationPlatform.IntegrationTests.Catalog;

/// <summary>
/// The real catalog endpoints, handlers and repository over HTTP on a test database: anonymous access
/// (FR-001), the 404 rule (FR-006), paging validation and the shared rate limit (FR-008).
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class CatalogEndpointsHttpTests(PostgresFixture fixture)
{
    private const string TestIpHeader = "X-Test-Client-Ip";

    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Guest_CanListAndOpenPublishedCourses_EvenWithAnInvalidToken()
    {
        await using var host = await StartAsync();
        var (published, _, _) = await host.SeedAsync();
        using var client = host.App.GetTestClient();

        var list = await client.GetAsync("/api/catalog/courses");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);

        var listJson = JsonNode.Parse(await list.Content.ReadAsStringAsync())!;
        Assert.Equal(1, listJson["totalCount"]!.GetValue<int>());
        var item = listJson["items"]![0]!;
        Assert.Equal(published.ToString(), item["id"]!.GetValue<string>());
        Assert.Equal("Learn **fast**", item["excerpt"]!.GetValue<string>());
        Assert.Equal("Maria Popescu", item["teacherDisplayName"]!.GetValue<string>());

        // FR-001: a stale or broken token must not turn a public read into a 401.
        using var withBadToken = new HttpRequestMessage(HttpMethod.Get, $"/api/catalog/courses/{published}");
        withBadToken.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-real-token");
        var details = await client.SendAsync(withBadToken);
        Assert.Equal(HttpStatusCode.OK, details.StatusCode);

        var detailsJson = JsonNode.Parse(await details.Content.ReadAsStringAsync())!;
        Assert.Equal("## Learn **fast**", detailsJson["description"]!.GetValue<string>());
        var session = detailsJson["sessions"]![0]!.AsObject();
        Assert.Equal("Scheduled", session["status"]!.GetValue<string>());
        Assert.False(session.ContainsKey("description"));
    }

    // FR-006, SC-004: Draft, Archived and unknown courses get the same 404.
    [Fact]
    public async Task Guest_GetsTheSame404ForDraftArchivedAndUnknownCourses()
    {
        await using var host = await StartAsync();
        var (_, draft, archived) = await host.SeedAsync();
        using var client = host.App.GetTestClient();

        var responses = new[] { draft, archived, Guid.NewGuid() }
            .Select(id => client.GetAsync($"/api/catalog/courses/{id}"))
            .ToArray();
        await Task.WhenAll(responses);

        var bodies = new List<string>();
        foreach (var response in responses.Select(task => task.Result))
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            bodies.Add(await response.Content.ReadAsStringAsync());
        }

        Assert.Single(bodies.Distinct());
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    public async Task InvalidPaging_Returns400(string query)
    {
        await using var host = await StartAsync();
        using var client = host.App.GetTestClient();

        var response = await client.GetAsync($"/api/catalog/courses?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // FR-008: 60 per minute per IP, shared by the list and details endpoints.
    [Fact]
    public async Task SixtyFirstCatalogRequestFromOneIp_Gets429_AnotherIpIsNotAffected()
    {
        await using var host = await StartAsync();
        using var client = host.App.GetTestClient();

        for (var request = 0; request < CatalogRateLimiting.PermitLimit; request++)
        {
            var path = request % 2 == 0
                ? "/api/catalog/courses"
                : $"/api/catalog/courses/{Guid.NewGuid()}";

            var allowed = await client.SendAsync(FromIp("10.0.0.1", path));
            Assert.NotEqual(HttpStatusCode.TooManyRequests, allowed.StatusCode);
        }

        var rejected = await client.SendAsync(FromIp("10.0.0.1", "/api/catalog/courses"));

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.True(rejected.Headers.RetryAfter?.Delta > TimeSpan.Zero);
        Assert.Equal("application/problem+json", rejected.Content.Headers.ContentType?.MediaType);

        var otherClient = await client.SendAsync(FromIp("10.0.0.2", "/api/catalog/courses"));
        Assert.Equal(HttpStatusCode.OK, otherClient.StatusCode);
    }

    private static HttpRequestMessage FromIp(string ip, string path)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add(TestIpHeader, ip);
        return request;
    }

    private async Task<CatalogHost> StartAsync()
    {
        var connectionString = await fixture.CreateDatabaseAsync();

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();

        builder.Services.AddSingleton<TimeProvider>(new TestClock(Now));
        builder.Services.AddDbContext<EducationPlatformDbContext>(options => options.UseNpgsql(connectionString));
        builder.Services.AddScoped<ICatalogReadRepository, CatalogReadRepository>();
        builder.Services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(CreateCourseCommand).Assembly);
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });
        builder.Services.AddValidatorsFromAssembly(typeof(CreateCourseCommand).Assembly);
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
        builder.Services.AddIdentityRateLimiting();
        builder.Services.AddCatalogRateLimiting();
        builder.Services.AddAuthentication(IdentityConstants.BearerScheme)
            .AddBearerToken(IdentityConstants.BearerScheme);
        builder.Services.AddAuthorization();
        builder.Services.AddFastEndpoints(options =>
            options.Filter = type => type.Namespace == typeof(GetCatalogCoursesEndpoint).Namespace);

        var app = builder.Build();

        app.UseExceptionHandler();

        // Lets a test choose its client IP, which TestServer leaves empty.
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

        return new CatalogHost(app, connectionString);
    }

    private sealed class CatalogHost(WebApplication app, string connectionString) : IAsyncDisposable
    {
        public WebApplication App { get; } = app;

        /// <summary>One Published course with a session, one Draft and one Archived.</summary>
        public async Task<(Guid Published, Guid Draft, Guid Archived)> SeedAsync()
        {
            await using var context = PostgresFixture.CreateDbContext(connectionString);
            var teacher = AddTeacher(context, "Maria Popescu");

            var published = AddCourse(context, teacher.Id, "Algebra", CourseStatus.Published, Now, "## Learn **fast**");
            AddSession(context, published.Id, "Week 1", Now.AddDays(1), description: "private");
            var draft = AddCourse(context, teacher.Id, "Draft", CourseStatus.Draft, Now);
            var archived = AddCourse(context, teacher.Id, "Archived", CourseStatus.Archived, Now);

            await context.SaveChangesAsync();
            return (published.Id, draft.Id, archived.Id);
        }

        public async ValueTask DisposeAsync()
        {
            await App.DisposeAsync();
            ClearPool(connectionString);
        }
    }
}
