using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Notifications;
using EducationPlatform.IntegrationTests.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPlatform.IntegrationTests.Notifications;

/// <summary>Retention on PostgreSQL (FR-009, research R13).</summary>
[Collection(PostgresCollection.Name)]
public sealed class NotificationCleanupTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 4, 15, 0, TimeSpan.Zero);

    [Fact]
    public async Task Cleanup_DeletesRowsOlderThanRetention_InBatches_AndKeepsNewerOnes()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var user = await NotificationSeed.UserAsync(connectionString, "Ana");
        var oldCount = CleanupNotifications.BatchSize + 7;

        await NotificationSeed.SaveAsync(connectionString, context =>
        {
            for (var i = 0; i < oldCount; i++)
            {
                context.Notifications.Add(Notification.Create(
                    user.Id, NotificationType.SessionScheduled, "{}", Now.AddDays(-181).AddSeconds(-i)));
            }

            context.Notifications.Add(Notification.Create(user.Id, NotificationType.SessionScheduled, "{}", Now.AddDays(-179)));
            context.Notifications.Add(Notification.Create(user.Id, NotificationType.DailyDigest, "{}", Now.AddHours(-1)));
            return Task.CompletedTask;
        });

        using var host = NotificationTestHost.Create(
            connectionString,
            services => services.AddSingleton<TimeProvider>(new TestClock(Now)));
        using (var scope = host.Services.CreateScope())
        {
            await ActivatorUtilities.CreateInstance<CleanupNotifications>(scope.ServiceProvider)
                .RunAsync(CancellationToken.None);
        }

        await using var check = PostgresFixture.CreateDbContext(connectionString);
        var left = await check.Notifications.Select(n => n.CreatedAt).ToListAsync();
        Assert.Equal(2, left.Count);
        Assert.All(left, createdAt => Assert.True(createdAt > Now.AddDays(-180)));
    }
}
