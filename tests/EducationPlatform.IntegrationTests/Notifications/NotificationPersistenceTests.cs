using EducationPlatform.Application.Common.Email;
using EducationPlatform.Application.Common.Email.Messages;
using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Notifications;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Persistence;
using EducationPlatform.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPlatform.IntegrationTests.Notifications;

/// <summary>The 011 tables, indexes and the same-save guarantee (FR-003, FR-004, data-model.md).</summary>
[Collection(PostgresCollection.Name)]
public sealed class NotificationPersistenceTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task SecondRowWithTheSameDedupKey_FailsOnTheUniqueIndex()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var user = await NotificationSeed.UserAsync(connectionString, "Ana");

        await NotificationSeed.SaveAsync(connectionString, context =>
        {
            context.Notifications.Add(Notification.Create(user.Id, NotificationType.DailyDigest, "{}", Now, dedupKey: "digest:x"));
            return Task.CompletedTask;
        });

        await using var context = PostgresFixture.CreateDbContext(connectionString);
        context.Notifications.Add(Notification.Create(user.Id, NotificationType.DailyDigest, "{}", Now, dedupKey: "digest:x"));

        var exception = await Assert.ThrowsAsync<UniqueConstraintViolationException>(() => context.SaveChangesAsync());
        Assert.Equal(NotificationConfiguration.DedupKeyIndexName, exception.ConstraintName);
    }

    [Fact]
    public async Task RowsWithoutDedupKey_AreNotUnique()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var user = await NotificationSeed.UserAsync(connectionString, "Ana");

        await NotificationSeed.SaveAsync(connectionString, context =>
        {
            context.Notifications.Add(Notification.Create(user.Id, NotificationType.SessionScheduled, "{}", Now));
            context.Notifications.Add(Notification.Create(user.Id, NotificationType.SessionScheduled, "{}", Now));
            return Task.CompletedTask;
        });

        await using var check = PostgresFixture.CreateDbContext(connectionString);
        Assert.Equal(2, await check.Notifications.CountAsync());
    }

    [Fact]
    public async Task DeletingAUser_DeletesTheirNotificationsAndPreferences()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var ana = await NotificationSeed.UserAsync(connectionString, "Ana");
        var ion = await NotificationSeed.UserAsync(connectionString, "Ion");

        await NotificationSeed.SaveAsync(connectionString, context =>
        {
            context.Notifications.Add(Notification.Create(ana.Id, NotificationType.DailyDigest, "{}", Now));
            context.Notifications.Add(Notification.Create(ion.Id, NotificationType.DailyDigest, "{}", Now));
            context.NotificationPreferences.Add(NotificationPreferences.Create(ana.Id, false, Now));
            return Task.CompletedTask;
        });

        await NotificationSeed.SaveAsync(connectionString, async context =>
            context.Users.Remove(await context.Users.SingleAsync(user => user.Id == ana.Id)));

        await using var check = PostgresFixture.CreateDbContext(connectionString);
        Assert.Equal(ion.Id, (await check.Notifications.SingleAsync()).UserId);
        Assert.Equal(0, await check.NotificationPreferences.CountAsync());
    }

    [Fact]
    public async Task PublishThenFailingSave_StoresNoNotificationAndNoEmail()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var ana = await NotificationSeed.UserAsync(connectionString, "Ana");
        using var host = NotificationTestHost.Create(connectionString);

        using (var scope = host.Services.CreateScope())
        {
            var publisher = scope.ServiceProvider.GetRequiredService<INotificationPublisher>();
            var context = scope.ServiceProvider.GetRequiredService<EducationPlatformDbContext>();

            await publisher.PublishAsync(
                new NotificationRequest(
                    NotificationType.SessionScheduled,
                    [ana.Id],
                    SessionChangedPayload.Scheduled(Guid.NewGuid(), "Algebra", Guid.NewGuid(), "Lesson", Now, Now.AddHours(1), null),
                    _ => NotificationEmail.Of(new TestEmail("Ana"))),
                CancellationToken.None);

            Assert.Single(context.ChangeTracker.Entries<Notification>());

            // The same user name again: a unique violation fails the whole save.
            context.Users.Add(new Infrastructure.Identity.ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = ana.UserName,
                NormalizedUserName = ana.NormalizedUserName,
                Email = "other@example.test",
            });

            await Assert.ThrowsAnyAsync<Exception>(() => context.SaveChangesAsync());
        }

        await using var check = PostgresFixture.CreateDbContext(connectionString);
        Assert.Equal(0, await check.Notifications.CountAsync());
        Assert.Equal(0, await check.OutgoingEmails.CountAsync());
    }

    [Fact]
    public async Task PublishThenSave_StoresTheNotificationAndTheEmailWithBothUnsubscribeUrls()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var ana = await NotificationSeed.UserAsync(connectionString, "Ana");
        using var host = NotificationTestHost.Create(connectionString);

        using (var scope = host.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<INotificationPublisher>().PublishAsync(
                new NotificationRequest(
                    NotificationType.SessionScheduled,
                    [ana.Id],
                    SessionChangedPayload.Scheduled(Guid.NewGuid(), "Algebra", Guid.NewGuid(), "Lesson", Now, Now.AddHours(1), null),
                    _ => NotificationEmail.Of(new TestEmail("Ana"))),
                CancellationToken.None);

            await scope.ServiceProvider.GetRequiredService<EducationPlatformDbContext>().SaveChangesAsync();
        }

        await using var check = PostgresFixture.CreateDbContext(connectionString);
        var notification = await check.Notifications.SingleAsync();
        Assert.Equal(ana.Id, notification.UserId);
        Assert.Contains("\"courseTitle\":\"Algebra\"", notification.PayloadJson.Replace(" ", string.Empty));

        var email = await check.OutgoingEmails.SingleAsync();
        Assert.Equal(ana.Email, email.ToAddress);
        Assert.StartsWith("http://localhost:5253/api/notifications/unsubscribe?token=", email.UnsubscribeUrl);
        Assert.StartsWith("http://localhost:5173/unsubscribe?token=", email.UnsubscribePageUrl);
    }
}
