using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.Recordings.Jobs.StartSessionRecording;
using EducationPlatform.Infrastructure;
using EducationPlatform.Infrastructure.Email;
using EducationPlatform.Infrastructure.Identity;
using EducationPlatform.Infrastructure.Jobs;
using EducationPlatform.Infrastructure.Persistence.Repositories;
using EducationPlatform.IntegrationTests.Email;
using EducationPlatform.IntegrationTests.Identity;
using EducationPlatform.IntegrationTests.Jobs;
using EducationPlatform.IntegrationTests.Notifications;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace EducationPlatform.IntegrationTests.CourseInvitations;

/// <summary>
/// Spec 008 on PostgreSQL: the production identity, job, email and notification registrations, the
/// invitation repositories, a clock the test controls and an email sender that accepts everything.
/// Handlers are built from the scope with the caller passed in.
/// </summary>
public sealed class InvitationTestHost : IDisposable
{
    private InvitationTestHost(JobsTestHost jobs, string connectionString, TestClock clock, CountingEmailSender sender)
    {
        Jobs = jobs;
        ConnectionString = connectionString;
        Clock = clock;
        Sender = sender;
    }

    public JobsTestHost Jobs { get; }

    public string ConnectionString { get; }

    public TestClock Clock { get; }

    public CountingEmailSender Sender { get; }

    public static async Task<InvitationTestHost> CreateAsync(
        PostgresFixture fixture,
        Action<IServiceCollection>? configure = null)
    {
        var connectionString = await fixture.CreateDatabaseAsync();

        // Whole seconds, so times read back from PostgreSQL compare equal.
        var now = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        var clock = new TestClock(now);
        var sender = new CountingEmailSender();

        var jobs = NotificationTestHost.Create(connectionString, services =>
        {
            services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
            services.AddPlatformIdentity();
            services.AddSingleton<TimeProvider>(clock);
            services.AddScoped<ICourseInvitationRepository, CourseInvitationRepository>();
            services.AddScoped<IUserProfileRepository, UserProfileRepository>();
            services.AddScoped<IEmailSender>(_ => sender);
            services.AddScoped<ILiveClassroomRepository, LiveClassroomRepository>();

            // Starting a session enqueues the recording (013); these tests don't record.
            services.AddJob<StartSessionRecordingJob, IgnoredJobHandler<StartSessionRecordingJob>>();
            configure?.Invoke(services);
        });

        var host = new InvitationTestHost(jobs, connectionString, clock, sender);
        await host.InScopeAsync(provider => provider.GetRequiredService<IdentitySeeder>().SeedAsync());
        return host;
    }

    public async Task InScopeAsync(Func<IServiceProvider, Task> action)
    {
        await using var scope = Jobs.Services.CreateAsyncScope();
        await action(scope.ServiceProvider);
    }

    public async Task<T> InScopeAsync<T>(Func<IServiceProvider, Task<T>> action)
    {
        await using var scope = Jobs.Services.CreateAsyncScope();
        return await action(scope.ServiceProvider);
    }

    /// <summary>Runs a handler built in a new scope, as <paramref name="user"/>.</summary>
    public Task<TResult> RunAsync<THandler, TResult>(ICurrentUser user, Func<THandler, Task<TResult>> action)
        where THandler : class =>
        InScopeAsync(provider => action(ActivatorUtilities.CreateInstance<THandler>(provider, user)));

    /// <summary>Creates a user with <see cref="UserManager{TUser}"/>, so emails are normalized and roles real.</summary>
    public Task<Guid> UserAsync(string email, string? role, string displayName, bool isActive = true) =>
        InScopeAsync(async provider =>
        {
            var users = provider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                DisplayName = displayName,
                IsActive = isActive
            };

            Assert.True((await users.CreateAsync(user, IdentityTestHost.Password)).Succeeded);
            if (role is not null)
            {
                Assert.True((await users.AddToRoleAsync(user, role)).Succeeded);
            }

            return user.Id;
        });

    /// <summary>Sends every due email with the counting sender, as the 009 jobs would.</summary>
    public async Task SendDueEmailsAsync()
    {
        while (await InScopeAsync(async provider =>
                   (await provider.GetRequiredService<EmailProcessor>().ProcessDueAsync(CancellationToken.None)).Claimed > 0))
        {
        }
    }

    public void Dispose()
    {
        Jobs.Dispose();

        // Each test has its own database and pool; close idle connections (see IdentityTestHost).
        using var connection = new NpgsqlConnection(ConnectionString);
        NpgsqlConnection.ClearPool(connection);
    }
}

/// <summary>A signed-in caller with fixed roles.</summary>
public sealed class Caller(Guid userId, params string[] roles) : ICurrentUser
{
    public Guid? UserId => userId;

    public bool IsAuthenticated => true;

    public IReadOnlyCollection<string> Roles => roles;

    public bool IsInRole(string role) => roles.Contains(role);
}
