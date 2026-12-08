using EducationPlatform.Application.Notifications.DTO;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Notifications;
using EducationPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EducationPlatform.IntegrationTests.Notifications;

/// <summary>022 research R2: notifications are pushed only after the save or transaction commits.</summary>
[Collection(PostgresCollection.Name)]
public sealed class NotificationPushInterceptorTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

    private readonly RecordingRealtime recorder = new();

    [Fact]
    public async Task AddedNotification_IsPushedAfterTheSave()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var student = await NotificationSeed.UserAsync(connectionString, "Student");
        var notification = NewNotification(student.Id);

        await using var context = CreateContext(connectionString);
        context.Notifications.Add(notification);
        await context.SaveChangesAsync();

        var pushed = Assert.Single(recorder.Created);
        Assert.Equal(student.Id, pushed.UserId);
        Assert.Equal(notification.Id, pushed.Notification.Id);
        Assert.Equal(NotificationType.MaterialAdded, pushed.Notification.Type);
        Assert.Equal(notification.PayloadJson, pushed.Notification.PayloadJson);
        Assert.Empty(recorder.Updated);
    }

    [Fact]
    public async Task FailedSave_PushesNothing()
    {
        var connectionString = await fixture.CreateDatabaseAsync();

        await using var context = CreateContext(connectionString);
        // No such user: the foreign key fails the save.
        context.Notifications.Add(NewNotification(Guid.NewGuid()));

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());

        Assert.Empty(recorder.Created);
    }

    [Fact]
    public async Task InsideATransaction_PushWaitsForCommit()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var student = await NotificationSeed.UserAsync(connectionString, "Student");

        await using var context = CreateContext(connectionString);
        await using var transaction = await context.Database.BeginTransactionAsync();
        context.Notifications.Add(NewNotification(student.Id));
        await context.SaveChangesAsync();

        Assert.Empty(recorder.Created);

        await transaction.CommitAsync();

        Assert.Single(recorder.Created);
    }

    [Fact]
    public async Task RolledBackTransaction_PushesNothing()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var student = await NotificationSeed.UserAsync(connectionString, "Student");

        await using (var context = CreateContext(connectionString))
        {
            await using var transaction = await context.Database.BeginTransactionAsync();
            context.Notifications.Add(NewNotification(student.Id));
            await context.SaveChangesAsync();
            await transaction.RollbackAsync();
        }

        Assert.Empty(recorder.Created);

        // A later save on a fresh context does not send the dropped item either.
        await using var next = CreateContext(connectionString);
        await next.SaveChangesAsync();
        Assert.Empty(recorder.Created);
    }

    [Fact]
    public async Task CombinedNotification_IsPushedAsUpdated()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var student = await NotificationSeed.UserAsync(connectionString, "Student");
        var notification = NewNotification(student.Id);
        await NotificationSeed.SaveAsync(connectionString, context =>
        {
            context.Notifications.Add(notification);
            return Task.CompletedTask;
        });

        await using var context = CreateContext(connectionString);
        var row = await context.Notifications.SingleAsync();
        row.ReplacePayload("""{"courseId":"c","courseTitle":"Algebra","count":2,"latestTitle":"Week 2"}""");
        await context.SaveChangesAsync();

        Assert.Empty(recorder.Created);
        var pushed = Assert.Single(recorder.Updated);
        Assert.Equal(notification.Id, pushed.Notification.Id);
        Assert.Contains("Week 2", pushed.Notification.PayloadJson);
    }

    [Fact]
    public async Task MarkRead_PushesNothing()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var student = await NotificationSeed.UserAsync(connectionString, "Student");
        await NotificationSeed.SaveAsync(connectionString, context =>
        {
            context.Notifications.Add(NewNotification(student.Id));
            return Task.CompletedTask;
        });

        await using var context = CreateContext(connectionString);
        (await context.Notifications.SingleAsync()).MarkRead(Now.AddMinutes(1));
        await context.SaveChangesAsync();

        Assert.Empty(recorder.Created);
        Assert.Empty(recorder.Updated);
    }

    [Fact]
    public async Task ThrowingRealtime_DoesNotFailTheSave()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var student = await NotificationSeed.UserAsync(connectionString, "Student");
        recorder.Throw = true;

        await using (var context = CreateContext(connectionString))
        {
            context.Notifications.Add(NewNotification(student.Id));
            await context.SaveChangesAsync();
        }

        await using var check = PostgresFixture.CreateDbContext(connectionString);
        Assert.Equal(1, await check.Notifications.CountAsync());
    }

    private EducationPlatformDbContext CreateContext(string connectionString)
    {
        var options = new DbContextOptionsBuilder<EducationPlatformDbContext>()
            .UseNpgsql(connectionString)
            .AddInterceptors(new NotificationPushInterceptor(
                recorder,
                NullLogger<NotificationPushInterceptor>.Instance))
            .Options;

        return new EducationPlatformDbContext(options);
    }

    private static Notification NewNotification(Guid userId) =>
        Notification.Create(
            userId,
            NotificationType.MaterialAdded,
            """{"courseId":"c","courseTitle":"Algebra","count":1,"latestTitle":"Week 1"}""",
            Now);

    private sealed class RecordingRealtime : INotificationRealtime
    {
        public List<RealtimeNotification> Created { get; } = [];

        public List<RealtimeNotification> Updated { get; } = [];

        public bool Throw { get; set; }

        public Task NotificationsCreatedAsync(
            IReadOnlyCollection<RealtimeNotification> notifications,
            CancellationToken cancellationToken = default)
        {
            if (Throw)
            {
                throw new InvalidOperationException("The hub is down.");
            }

            Created.AddRange(notifications);
            return Task.CompletedTask;
        }

        public Task NotificationsUpdatedAsync(
            IReadOnlyCollection<RealtimeNotification> notifications,
            CancellationToken cancellationToken = default)
        {
            if (Throw)
            {
                throw new InvalidOperationException("The hub is down.");
            }

            Updated.AddRange(notifications);
            return Task.CompletedTask;
        }

        public Task ReadStateChangedAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
