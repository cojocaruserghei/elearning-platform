using System.Text.Json;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Notifications;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Domain.Enums;
using EducationPlatform.IntegrationTests.Identity;
using EducationPlatform.IntegrationTests.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPlatform.IntegrationTests.Notifications;

/// <summary>Combining within 5 minutes on PostgreSQL (FR-008, research R7), with 012's <c>MaterialAdded</c>.</summary>
[Collection(PostgresCollection.Name)]
public sealed class NotificationCombiningTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private readonly TestClock clock = new(Now);
    private readonly Guid courseId = Guid.NewGuid();

    [Fact]
    public async Task PublishWithinFiveMinutes_UpdatesTheSameRow_AndLaterAddsANewOne()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var student = await NotificationSeed.UserAsync(connectionString, "Student");
        using var host = Host(connectionString);

        await PublishAsync(host, student.Id, "Week 1 slides");
        clock.Advance(TimeSpan.FromMinutes(3));
        await PublishAsync(host, student.Id, "Week 1 exercises");

        await using (var check = PostgresFixture.CreateDbContext(connectionString))
        {
            var row = await check.Notifications.SingleAsync();
            using var payload = JsonDocument.Parse(row.PayloadJson);
            Assert.Equal(2, payload.RootElement.GetProperty("count").GetInt32());
            Assert.Equal("Week 1 exercises", payload.RootElement.GetProperty("latestTitle").GetString());
        }

        clock.Advance(TimeSpan.FromMinutes(6));
        await PublishAsync(host, student.Id, "Week 2 slides");

        await using (var check = PostgresFixture.CreateDbContext(connectionString))
        {
            Assert.Equal(2, await check.Notifications.CountAsync());
        }
    }

    [Fact]
    public async Task ReadRow_IsNeverChanged()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var student = await NotificationSeed.UserAsync(connectionString, "Student");
        using var host = Host(connectionString);

        await PublishAsync(host, student.Id, "Week 1 slides");
        await NotificationSeed.SaveAsync(connectionString, async context =>
            (await context.Notifications.SingleAsync()).MarkRead(Now.AddMinutes(1)));
        clock.Advance(TimeSpan.FromMinutes(2));
        await PublishAsync(host, student.Id, "Week 1 exercises");

        await using var check = PostgresFixture.CreateDbContext(connectionString);
        var rows = await check.Notifications.OrderBy(row => row.Id).ToListAsync();
        Assert.Equal(2, rows.Count);
        Assert.Contains("Week 1 slides", rows[0].PayloadJson);
        Assert.NotNull(rows[0].ReadAt);
        Assert.Contains("Week 1 exercises", rows[1].PayloadJson);
        Assert.Null(rows[1].ReadAt);
    }

    private JobsTestHost Host(string connectionString) =>
        NotificationTestHost.Create(connectionString, services => services.AddSingleton<TimeProvider>(clock));

    private async Task PublishAsync(JobsTestHost host, Guid userId, string title)
    {
        using var scope = host.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<INotificationPublisher>().PublishAsync(
            new NotificationRequest(
                NotificationType.MaterialAdded,
                [userId],
                MaterialAddedPayload.Create(courseId, "Algebra", 1, title),
                CombineKey: $"material:{courseId}"),
            CancellationToken.None);
        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
    }
}
