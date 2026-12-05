using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Infrastructure;
using EducationPlatform.Infrastructure.Identity;
using EducationPlatform.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Npgsql;

namespace EducationPlatform.IntegrationTests.Identity;

/// <summary>
/// The production identity registrations (<c>AddPlatformIdentity</c>) on a fresh test database, with
/// the roles seeded and a clock the test controls.
/// </summary>
public sealed class IdentityTestHost : IAsyncDisposable
{
    /// <summary>A test-only password that meets 005 FR-002.</summary>
    public const string Password = "Test-Password-1234";

    private IdentityTestHost(ServiceProvider services, TestClock clock, string connectionString)
    {
        Services = services;
        Clock = clock;
        ConnectionString = connectionString;
    }

    public ServiceProvider Services { get; }

    public TestClock Clock { get; }

    public string ConnectionString { get; }

    public static async Task<IdentityTestHost> CreateAsync(
        PostgresFixture fixture,
        string environmentName = "Production",
        IReadOnlyDictionary<string, string?>? settings = null)
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var clock = new TestClock(DateTimeOffset.UtcNow);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings ?? new Dictionary<string, string?>())
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton<IHostEnvironment>(new HostingEnvironment { EnvironmentName = environmentName });
        services.AddSingleton<TimeProvider>(clock);
        services.AddDbContext<EducationPlatformDbContext>(options => options.UseNpgsql(connectionString));
        services.AddPlatformIdentity();

        var host = new IdentityTestHost(
            services.BuildServiceProvider(validateScopes: true),
            clock,
            connectionString);

        await host.InScopeAsync(provider => provider.GetRequiredService<IdentitySeeder>().SeedAsync());

        return host;
    }

    public async Task InScopeAsync(Func<IServiceProvider, Task> action)
    {
        await using var scope = Services.CreateAsyncScope();
        await action(scope.ServiceProvider);
    }

    public async Task<T> InScopeAsync<T>(Func<IServiceProvider, Task<T>> action)
    {
        await using var scope = Services.CreateAsyncScope();
        return await action(scope.ServiceProvider);
    }

    public Task<T> IdentityAsync<T>(Func<IIdentityService, Task<T>> action) =>
        InScopeAsync(provider => action(provider.GetRequiredService<IIdentityService>()));

    public Task<T> TokensAsync<T>(Func<IAuthTokenService, Task<T>> action) =>
        InScopeAsync(provider => action(provider.GetRequiredService<IAuthTokenService>()));

    public Task<T> UsersAsync<T>(Func<UserManager<ApplicationUser>, Task<T>> action) =>
        InScopeAsync(provider => action(provider.GetRequiredService<UserManager<ApplicationUser>>()));

    /// <summary>Creates a user directly through <see cref="UserManager{TUser}"/>.</summary>
    public Task<Guid> CreateUserAsync(
        string email,
        string? role = null,
        bool isActive = true,
        string displayName = "Test User") =>
        UsersAsync(async users =>
        {
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                DisplayName = displayName,
                IsActive = isActive
            };

            Assert.True((await users.CreateAsync(user, Password)).Succeeded);

            if (role is not null)
            {
                Assert.True((await users.AddToRoleAsync(user, role)).Succeeded);
            }

            return user.Id;
        });

    public Task<ApplicationUser> GetUserAsync(Guid userId) =>
        UsersAsync(async users => (await users.FindByIdAsync(userId.ToString()))!);

    public Task<IList<string>> GetRolesAsync(Guid userId) =>
        UsersAsync(async users => await users.GetRolesAsync((await users.FindByIdAsync(userId.ToString()))!));

    public async ValueTask DisposeAsync()
    {
        await Services.DisposeAsync();

        // Each test has its own database and so its own pool. Close its idle connections, or the
        // shared container runs out of connections (53300) before the later test classes run.
        await using var connection = new NpgsqlConnection(ConnectionString);
        NpgsqlConnection.ClearPool(connection);
    }
}
