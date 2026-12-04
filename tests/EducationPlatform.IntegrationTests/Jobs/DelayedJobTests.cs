using EducationPlatform.Domain.Entities;
using EducationPlatform.Infrastructure.Identity;
using EducationPlatform.Infrastructure.Jobs;
using EducationPlatform.Infrastructure.Persistence;
using Hangfire;
using Hangfire.States;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPlatform.IntegrationTests.Jobs;

[Collection(PostgresCollection.Name)]
public sealed class DelayedJobTests(PostgresFixture fixture)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(40);

    [Fact]
    public async Task ScheduledJob_SurvivesRestart_RunsOnceWithin30SecondsOfDueTime()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var jobId = Guid.NewGuid();
        var dueAt = DateTimeOffset.UtcNow.AddSeconds(4);

        using (var firstRun = new JobsTestHost(connectionString))
        {
            using var scope = firstRun.Services.CreateScope();
            var scheduler = scope.ServiceProvider.GetRequiredService<HangfireJobScheduler>();
            scheduler.Schedule(new RecordingJob(jobId), dueAt);
            scheduler.HandOver();

            firstRun.StartServer("before-restart");
        }

        Assert.Equal(0, JobRuns.CountFor(jobId));

        using var secondRun = new JobsTestHost(connectionString);
        secondRun.StartServer("after-restart");

        Assert.True(await Eventually.HoldsAsync(() => JobRuns.CountFor(jobId) > 0, Timeout));
        Assert.True(DateTimeOffset.UtcNow - dueAt < TimeSpan.FromSeconds(30));

        await Task.Delay(TimeSpan.FromSeconds(3));
        Assert.Equal(1, JobRuns.CountFor(jobId));
    }

    [Fact]
    public async Task SuccessfulSave_HandsJobOver()
    {
        using var host = new JobsTestHost(await fixture.CreateDatabaseAsync());
        using var scope = host.Services.CreateScope();
        var (dbContext, scheduler) = Resolve(scope);

        scheduler.Schedule(new RecordingJob(Guid.NewGuid()), DateTimeOffset.UtcNow.AddHours(1));
        dbContext.Users.Add(NewUser());
        await dbContext.SaveChangesAsync();

        Assert.Equal(1, host.Storage.GetMonitoringApi().ScheduledCount());
        Assert.Equal(0, scheduler.PendingCount);
    }

    [Fact]
    public async Task FailedSave_HandsNoJobOver()
    {
        using var host = new JobsTestHost(await fixture.CreateDatabaseAsync());
        using var scope = host.Services.CreateScope();
        var (dbContext, scheduler) = Resolve(scope);

        scheduler.Schedule(new RecordingJob(Guid.NewGuid()), DateTimeOffset.UtcNow.AddHours(1));
        // The teacher doesn't exist, so the foreign key makes the save fail.
        dbContext.Courses.Add(Course.Create("Algebra", null, Guid.NewGuid(), DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => dbContext.SaveChangesAsync());

        Assert.Equal(0, host.Storage.GetMonitoringApi().ScheduledCount());
        Assert.Equal(0, scheduler.PendingCount);
    }

    [Fact]
    public async Task ExplicitTransaction_HandsJobOverOnlyAfterCommit()
    {
        using var host = new JobsTestHost(await fixture.CreateDatabaseAsync());
        using var scope = host.Services.CreateScope();
        var (dbContext, scheduler) = Resolve(scope);
        var monitoring = host.Storage.GetMonitoringApi();

        await using var transaction = await dbContext.Database.BeginTransactionAsync();
        scheduler.Schedule(new RecordingJob(Guid.NewGuid()), DateTimeOffset.UtcNow.AddHours(1));
        dbContext.Users.Add(NewUser());
        await dbContext.SaveChangesAsync();

        Assert.Equal(0, monitoring.ScheduledCount());

        await transaction.CommitAsync();

        Assert.Equal(1, monitoring.ScheduledCount());
    }

    [Fact]
    public async Task ExplicitTransaction_RolledBack_HandsNoJobOver()
    {
        using var host = new JobsTestHost(await fixture.CreateDatabaseAsync());
        using var scope = host.Services.CreateScope();
        var (dbContext, scheduler) = Resolve(scope);

        await using (var transaction = await dbContext.Database.BeginTransactionAsync())
        {
            scheduler.Schedule(new RecordingJob(Guid.NewGuid()), DateTimeOffset.UtcNow.AddHours(1));
            dbContext.Users.Add(NewUser());
            await dbContext.SaveChangesAsync();
            await transaction.RollbackAsync();
        }

        Assert.Equal(0, host.Storage.GetMonitoringApi().ScheduledCount());
        Assert.Equal(0, scheduler.PendingCount);
    }

    [Fact]
    public async Task ThrowingJob_IsRetriedThenEndsFailedAfterItsLimit()
    {
        using var host = new JobsTestHost(await fixture.CreateDatabaseAsync());
        var jobId = Guid.NewGuid();
        var monitoring = host.Storage.GetMonitoringApi();

        using (var scope = host.Services.CreateScope())
        {
            var scheduler = scope.ServiceProvider.GetRequiredService<HangfireJobScheduler>();
            scheduler.Enqueue(new FailingJob(jobId));
            scheduler.HandOver();
        }

        host.StartServer("retry");

        // First failure: one attempt left, so the job is scheduled again with a delay.
        Assert.True(await Eventually.HoldsAsync(() => monitoring.ScheduledCount() == 1, Timeout));
        var retriedJobId = monitoring.ScheduledJobs(0, 1).Single().Key;
        using (var connection = host.Storage.GetConnection())
        {
            Assert.Equal("1", connection.GetJobParameter(retriedJobId, "RetryCount"));
        }

        Assert.Equal(1, JobRuns.CountFor(jobId));

        // Run the retry now instead of waiting for Hangfire's delay; it fails again and has no attempts left.
        host.Services.GetRequiredService<IBackgroundJobClient>().Requeue(retriedJobId, ScheduledState.StateName);

        Assert.True(await Eventually.HoldsAsync(() => monitoring.FailedCount() == 1, Timeout));
        Assert.Equal(FailingJob.MaxAttempts, JobRuns.CountFor(jobId));
        Assert.Equal(0, monitoring.ScheduledCount());
    }

    private static (EducationPlatformDbContext DbContext, HangfireJobScheduler Scheduler) Resolve(IServiceScope scope) =>
        (scope.ServiceProvider.GetRequiredService<EducationPlatformDbContext>(),
            scope.ServiceProvider.GetRequiredService<HangfireJobScheduler>());

    private static ApplicationUser NewUser()
    {
        var id = Guid.NewGuid();
        return new ApplicationUser
        {
            Id = id,
            UserName = $"user-{id:N}",
            Email = $"user-{id:N}@example.test",
            DisplayName = "Test user",
        };
    }
}
