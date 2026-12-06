using EducationPlatform.Infrastructure.Identity;
using EducationPlatform.Infrastructure.Jobs;
using EducationPlatform.Infrastructure.Persistence;
using EducationPlatform.IntegrationTests.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPlatform.IntegrationTests.Persistence;

/// <summary>
/// <c>IUnitOfWork.ExecuteInTransactionAsync</c> (spec 012 data-model.md, research R5) with the 015
/// interceptor: jobs scheduled inside reach Hangfire only after the commit.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class UnitOfWorkTransactionTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Work_Returns_CommitsRowsAndHandsTheJobOverAfterCommit()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        using var host = new JobsTestHost(connectionString);
        using var scope = host.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<EducationPlatformDbContext>();
        var scheduler = scope.ServiceProvider.GetRequiredService<HangfireJobScheduler>();
        var monitoring = host.Storage.GetMonitoringApi();
        var user = NewUser();
        long scheduledInside = -1;

        var result = await context.ExecuteInTransactionAsync(async ct =>
        {
            context.Users.Add(user);
            scheduler.Schedule(new RecordingJob(Guid.NewGuid()), DateTimeOffset.UtcNow.AddHours(1));
            await context.SaveChangesAsync(ct);
            scheduledInside = monitoring.ScheduledCount();
            return 42;
        });

        Assert.Equal(42, result);
        Assert.Equal(0, scheduledInside);
        Assert.Equal(1, monitoring.ScheduledCount());

        await using var check = PostgresFixture.CreateDbContext(connectionString);
        Assert.True(await check.Users.AnyAsync(u => u.Id == user.Id));
    }

    [Fact]
    public async Task Work_Throws_RollsBackRowsAndHandsNoJobOver()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        using var host = new JobsTestHost(connectionString);
        using var scope = host.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<EducationPlatformDbContext>();
        var scheduler = scope.ServiceProvider.GetRequiredService<HangfireJobScheduler>();
        var user = NewUser();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            context.ExecuteInTransactionAsync<int>(async ct =>
            {
                context.Users.Add(user);
                scheduler.Schedule(new RecordingJob(Guid.NewGuid()), DateTimeOffset.UtcNow.AddHours(1));
                await context.SaveChangesAsync(ct);
                throw new InvalidOperationException("Failed after the save.");
            }));

        Assert.Equal(0, host.Storage.GetMonitoringApi().ScheduledCount());
        Assert.Equal(0, scheduler.PendingCount);
        Assert.Null(context.Database.CurrentTransaction);

        await using var check = PostgresFixture.CreateDbContext(connectionString);
        Assert.False(await check.Users.AnyAsync(u => u.Id == user.Id));
    }

    private static ApplicationUser NewUser()
    {
        var id = Guid.NewGuid();
        return new ApplicationUser
        {
            Id = id,
            UserName = $"user-{id:N}",
            Email = $"user-{id:N}@example.test",
            DisplayName = "Test user"
        };
    }
}
