using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Notifications;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.IntegrationTests.Notifications;

/// <summary>US1 queries on PostgreSQL: order, count, mark all read, own rows only (research R11).</summary>
[Collection(PostgresCollection.Name)]
public sealed class NotificationRepositoryTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task GetPage_NewestFirst_WithTheIdBreakingTies()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var ana = await NotificationSeed.UserAsync(connectionString, "Ana");
        var older = Notification.Create(ana.Id, NotificationType.SessionScheduled, "{}", Now.AddMinutes(-1));
        var sameTimeA = Notification.Create(ana.Id, NotificationType.SessionScheduled, "{}", Now);
        var sameTimeB = Notification.Create(ana.Id, NotificationType.SessionScheduled, "{}", Now);

        await NotificationSeed.SaveAsync(connectionString, context =>
        {
            context.Notifications.AddRange(older, sameTimeA, sameTimeB);
            return Task.CompletedTask;
        });

        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var (items, total) = await new NotificationRepository(context).GetPageForUserAsync(ana.Id, 1, 2);

        Assert.Equal(3, total);
        var expectedFirst = new[] { sameTimeA, sameTimeB }.MaxBy(n => n.Id)!;
        Assert.Equal([expectedFirst.Id, new[] { sameTimeA, sameTimeB }.MinBy(n => n.Id)!.Id], items.Select(n => n.Id));
    }

    [Fact]
    public async Task CountUnread_And_MarkAllRead_TouchOnlyTheCallersUnreadRows()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var ana = await NotificationSeed.UserAsync(connectionString, "Ana");
        var ion = await NotificationSeed.UserAsync(connectionString, "Ion");
        var read = Notification.Create(ana.Id, NotificationType.DailyDigest, "{}", Now.AddDays(-2));
        read.MarkRead(Now.AddDays(-1));

        await NotificationSeed.SaveAsync(connectionString, context =>
        {
            context.Notifications.AddRange(
                Notification.Create(ana.Id, NotificationType.DailyDigest, "{}", Now),
                Notification.Create(ana.Id, NotificationType.SessionScheduled, "{}", Now),
                read,
                Notification.Create(ion.Id, NotificationType.DailyDigest, "{}", Now));
            return Task.CompletedTask;
        });

        await using (var context = PostgresFixture.CreateDbContext(connectionString))
        {
            var repository = new NotificationRepository(context);
            Assert.Equal(2, await repository.CountUnreadAsync(ana.Id));
            Assert.Equal(2, await repository.MarkAllReadAsync(ana.Id, Now.AddHours(1)));
            Assert.Equal(0, await repository.CountUnreadAsync(ana.Id));
        }

        await using var check = PostgresFixture.CreateDbContext(connectionString);
        Assert.Equal(1, await check.Notifications.CountAsync(n => n.UserId == ion.Id && n.ReadAt == null));
        Assert.Equal(Now.AddDays(-1), (await check.Notifications.SingleAsync(n => n.Id == read.Id)).ReadAt);
    }

    [Fact]
    public async Task GetForUser_NeverReturnsAnotherUsersRow()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var ana = await NotificationSeed.UserAsync(connectionString, "Ana");
        var ion = await NotificationSeed.UserAsync(connectionString, "Ion");
        var anas = Notification.Create(ana.Id, NotificationType.DailyDigest, "{}", Now);

        await NotificationSeed.SaveAsync(connectionString, context =>
        {
            context.Notifications.Add(anas);
            return Task.CompletedTask;
        });

        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var repository = new NotificationRepository(context);

        Assert.NotNull(await repository.GetForUserAsync(anas.Id, ana.Id));
        Assert.Null(await repository.GetForUserAsync(anas.Id, ion.Id));
    }
}
