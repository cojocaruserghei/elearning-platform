using System.Text.Json;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.UseCases.Commands.SendDailyDigests;
using EducationPlatform.Domain.Enums;
using EducationPlatform.IntegrationTests.Identity;
using EducationPlatform.IntegrationTests.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPlatform.IntegrationTests.Notifications;

/// <summary>
/// The morning digest on PostgreSQL (US2, FR-003, SC-002, research R6). The seed has one session that
/// counts and one of each kind that doesn't: before 07:00, tomorrow, Cancelled, Completed, in an Archived
/// course; and a Withdrawn, a deactivated and an idle user.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class DailyDigestTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset Today = new(2026, 12, 5, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset RunAt = Today.AddHours(7);

    [Fact]
    public async Task TwoRuns_GiveOneDigestPerUser_AndOneEmailEach()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var world = await SeedAsync(connectionString);
        using var host = Host(connectionString);

        var first = await RunAsync(host);
        var second = await RunAsync(host);

        Assert.Equal(new SendDailyDigestsResult(new DateOnly(2026, 12, 5), 2, 0), first);
        Assert.Equal(new SendDailyDigestsResult(new DateOnly(2026, 12, 5), 0, 2), second);

        await using var check = PostgresFixture.CreateDbContext(connectionString);
        var digests = await check.Notifications.Where(n => n.Type == NotificationType.DailyDigest).ToListAsync();
        Assert.Equal(
            new[] { world.TeacherId, world.StudentId }.Order(),
            digests.Select(d => d.UserId).Order());
        Assert.Equal(2, await check.OutgoingEmails.CountAsync(e => e.Template == "DailyDigest"));

        using var teacherPayload = JsonDocument.Parse(digests.Single(d => d.UserId == world.TeacherId).PayloadJson);
        var teaching = teacherPayload.RootElement.GetProperty("teaching");
        Assert.Equal("Lesson today", Assert.Single(teaching.EnumerateArray()).GetProperty("sessionTitle").GetString());
        Assert.Equal(0, teacherPayload.RootElement.GetProperty("attending").GetArrayLength());

        using var studentPayload = JsonDocument.Parse(digests.Single(d => d.UserId == world.StudentId).PayloadJson);
        Assert.Equal(0, studentPayload.RootElement.GetProperty("teaching").GetArrayLength());
        Assert.Single(studentPayload.RootElement.GetProperty("attending").EnumerateArray());
    }

    [Fact]
    public async Task TwoRunsAtOnce_StillGiveOneDigestPerUser()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        await SeedAsync(connectionString);
        using var host = Host(connectionString);

        var results = await Task.WhenAll(RunAsync(host), RunAsync(host));

        Assert.Equal(2, results.Sum(r => r.Created));

        await using var check = PostgresFixture.CreateDbContext(connectionString);
        Assert.Equal(2, await check.Notifications.CountAsync(n => n.Type == NotificationType.DailyDigest));
        Assert.Equal(2, await check.OutgoingEmails.CountAsync(e => e.Template == "DailyDigest"));
    }

    [Fact]
    public async Task Query_LeavesOutSessionsOutsideTheWindowOrNotHappening()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var world = await SeedAsync(connectionString);
        using var host = Host(connectionString);
        using var scope = host.Services.CreateScope();

        var entries = await scope.ServiceProvider.GetRequiredService<IDailyDigestQuery>()
            .GetDigestAsync(RunAt, Today.AddDays(1));

        Assert.Equal(new[] { world.TeacherId, world.StudentId }.Order(), entries.Select(e => e.UserId));
        Assert.All(
            entries.SelectMany(e => e.Teaching.Concat(e.Attending)),
            item => Assert.Equal("Lesson today", item.SessionTitle));
    }

    private static JobsTestHost Host(string connectionString) =>
        NotificationTestHost.Create(
            connectionString,
            services => services.AddSingleton<TimeProvider>(new TestClock(RunAt)));

    private static async Task<SendDailyDigestsResult> RunAsync(JobsTestHost host)
    {
        using var scope = host.Services.CreateScope();
        var services = scope.ServiceProvider;
        var handler = new SendDailyDigestsCommandHandler(
            services.GetRequiredService<IDailyDigestQuery>(),
            services.GetRequiredService<INotificationRepository>(),
            services.GetRequiredService<INotificationPublisher>(),
            services.GetRequiredService<IUnitOfWork>(),
            services.GetRequiredService<TimeProvider>());

        return await handler.Handle(new SendDailyDigestsCommand(BatchSize: 1), CancellationToken.None);
    }

    // A teacher and an Active student with one session today; everyone else has nothing today.
    private static async Task<(Guid TeacherId, Guid StudentId)> SeedAsync(string connectionString)
    {
        var teacher = await NotificationSeed.UserAsync(connectionString, "Teacher");
        var student = await NotificationSeed.UserAsync(connectionString, "Student");
        var withdrawn = await NotificationSeed.UserAsync(connectionString, "Withdrawn");
        var inactive = await NotificationSeed.UserAsync(connectionString, "Inactive", isActive: false);
        await NotificationSeed.UserAsync(connectionString, "Idle");

        var course = await NotificationSeed.PublishedCourseAsync(connectionString, teacher.Id, RunAt);
        await NotificationSeed.EnrollAsync(connectionString, course.Id, student.Id, RunAt);
        await NotificationSeed.EnrollAsync(connectionString, course.Id, withdrawn.Id, RunAt, withdrawn: true);
        await NotificationSeed.EnrollAsync(connectionString, course.Id, inactive.Id, RunAt);

        await NotificationSeed.SessionAsync(connectionString, course.Id, Today.AddHours(9), "Lesson today");
        await NotificationSeed.SessionAsync(connectionString, course.Id, Today.AddHours(6), "Before the window");
        await NotificationSeed.SessionAsync(connectionString, course.Id, Today.AddDays(1).AddHours(8), "Tomorrow");
        await NotificationSeed.SessionAsync(
            connectionString, course.Id, Today.AddHours(15), "Cancelled", s => s.Cancel(RunAt.AddDays(-1), "Ill"));
        await NotificationSeed.SessionAsync(
            connectionString,
            course.Id,
            Today.AddHours(16),
            "Completed",
            s =>
            {
                s.Start(Today.AddHours(16));
                s.Complete(Today.AddHours(17));
            });

        var archivedTeacher = await NotificationSeed.UserAsync(connectionString, "ArchivedTeacher");
        var archived = await NotificationSeed.PublishedCourseAsync(connectionString, archivedTeacher.Id, RunAt, "Old");
        await NotificationSeed.SaveAsync(connectionString, async context =>
        {
            var tracked = await context.Courses.SingleAsync(c => c.Id == archived.Id);
            tracked.Archive(RunAt.AddDays(-1));
        });
        await NotificationSeed.SessionAsync(connectionString, archived.Id, Today.AddHours(10), "Archived course");

        return (teacher.Id, student.Id);
    }
}
