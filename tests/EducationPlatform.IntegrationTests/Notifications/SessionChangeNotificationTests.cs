using System.Text.Json;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.CancelCourseSession;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.CreateCourseSession;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.RescheduleCourseSession;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.IntegrationTests.Identity;
using EducationPlatform.IntegrationTests.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPlatform.IntegrationTests.Notifications;

/// <summary>
/// Session changes through the real 003 handlers and the publisher, on PostgreSQL (US3, 003 FR-015).
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class SessionChangeNotificationTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset StartsAt = Now.AddDays(2);

    [Fact]
    public async Task Create_NotifiesActiveStudentsOnly_AndEmailsThoseWhoWantIt()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var world = await SeedAsync(connectionString);
        using var host = Host(connectionString);

        var created = await CreateAsync(host, world.TeacherId, world.CourseId);

        Assert.True(created.Succeeded);

        await using var check = PostgresFixture.CreateDbContext(connectionString);
        var rows = await check.Notifications.ToListAsync();
        Assert.All(rows, row => Assert.Equal(NotificationType.SessionScheduled, row.Type));
        Assert.Equal(
            new[] { world.StudentId, world.QuietStudentId }.Order(),
            rows.Select(row => row.UserId).Order());

        var email = await check.OutgoingEmails.SingleAsync();
        Assert.Equal("SessionScheduled", email.Template);
        Assert.Equal(world.StudentEmail, email.ToAddress);
        Assert.StartsWith("http://localhost:5253/api/notifications/unsubscribe?token=", email.UnsubscribeUrl);
        Assert.Contains("/unsubscribe?token=", email.UnsubscribePageUrl);
        Assert.DoesNotContain("/api/", email.UnsubscribePageUrl);

        using var model = JsonDocument.Parse(email.ModelJson!);
        Assert.Equal("Lesson 1", model.RootElement.GetProperty("sessionTitle").GetString());
        Assert.Equal("Bring a calculator", model.RootElement.GetProperty("description").GetString());
    }

    [Fact]
    public async Task RescheduleAndCancel_EachNotifyWithTheReason()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var world = await SeedAsync(connectionString);
        using var host = Host(connectionString);
        var sessionId = (await CreateAsync(host, world.TeacherId, world.CourseId)).Session!.Id;
        clock.Advance(TimeSpan.FromMinutes(1));

        using (var scope = host.Services.CreateScope())
        {
            var handler = new RescheduleCourseSessionCommandHandler(
                new TeacherUser(world.TeacherId),
                Get<ICourseRepository>(scope),
                Get<ICourseSessionRepository>(scope),
                Get<IUnitOfWork>(scope),
                Get<TimeProvider>(scope),
                Get<ISessionChangeNotifier>(scope));
            var result = await handler.Handle(
                new RescheduleCourseSessionCommand(world.CourseId, sessionId, StartsAt.AddDays(1), StartsAt.AddDays(1).AddHours(1), "Room change"),
                CancellationToken.None);
            Assert.True(result.Succeeded);
        }

        clock.Advance(TimeSpan.FromMinutes(1));

        using (var scope = host.Services.CreateScope())
        {
            var handler = new CancelCourseSessionCommandHandler(
                new TeacherUser(world.TeacherId),
                Get<ICourseRepository>(scope),
                Get<ICourseSessionRepository>(scope),
                Get<IUnitOfWork>(scope),
                Get<TimeProvider>(scope),
                Get<ISessionChangeNotifier>(scope));
            var result = await handler.Handle(
                new CancelCourseSessionCommand(world.CourseId, sessionId, "Teacher is ill"),
                CancellationToken.None);
            Assert.True(result.Succeeded);
        }

        await using var check = PostgresFixture.CreateDbContext(connectionString);
        var studentRows = await check.Notifications
            .Where(row => row.UserId == world.StudentId)
            .OrderBy(row => row.Id)
            .ToListAsync();
        Assert.Equal(
            [NotificationType.SessionScheduled, NotificationType.SessionRescheduled, NotificationType.SessionCancelled],
            studentRows.Select(row => row.Type));
        Assert.Contains("Room change", studentRows[1].PayloadJson);
        Assert.Contains("previousStartsAt", studentRows[1].PayloadJson);
        Assert.Contains("Teacher is ill", studentRows[2].PayloadJson);

        Assert.Equal(0, await check.Notifications.CountAsync(row => row.UserId == world.TeacherId));

        var templates = await check.OutgoingEmails.Select(email => email.Template).ToListAsync();
        Assert.Equal(
            new[] { "SessionCancelled", "SessionRescheduled", "SessionScheduled" },
            templates.Order());
        Assert.Contains(
            "Teacher is ill",
            (await check.OutgoingEmails.SingleAsync(email => email.Template == "SessionCancelled")).ModelJson);
    }

    private readonly TestClock clock = new(Now);

    private JobsTestHost Host(string connectionString) =>
        NotificationTestHost.Create(connectionString, services => services.AddSingleton<TimeProvider>(clock));

    private static T Get<T>(IServiceScope scope)
        where T : notnull => scope.ServiceProvider.GetRequiredService<T>();

    private static async Task<CreateCourseSessionResult> CreateAsync(JobsTestHost host, Guid teacherId, Guid courseId)
    {
        using var scope = host.Services.CreateScope();
        var handler = new CreateCourseSessionCommandHandler(
            new TeacherUser(teacherId),
            Get<ICourseRepository>(scope),
            Get<ICourseSessionRepository>(scope),
            Get<IUnitOfWork>(scope),
            Get<TimeProvider>(scope),
            Get<ISessionChangeNotifier>(scope));

        return await handler.Handle(
            new CreateCourseSessionCommand(courseId, "Lesson 1", "Bring a calculator", StartsAt, StartsAt.AddHours(1)),
            CancellationToken.None);
    }

    // An Active student with email on, one with email off, a Withdrawn one and a deactivated one.
    private static async Task<(Guid TeacherId, Guid CourseId, Guid StudentId, string StudentEmail, Guid QuietStudentId)>
        SeedAsync(string connectionString)
    {
        var teacher = await NotificationSeed.UserAsync(connectionString, "Teacher");
        var student = await NotificationSeed.UserAsync(connectionString, "Student");
        var quiet = await NotificationSeed.UserAsync(connectionString, "Quiet");
        var withdrawn = await NotificationSeed.UserAsync(connectionString, "Withdrawn");
        var inactive = await NotificationSeed.UserAsync(connectionString, "Inactive", isActive: false);

        var course = await NotificationSeed.PublishedCourseAsync(connectionString, teacher.Id, Now);
        await NotificationSeed.EnrollAsync(connectionString, course.Id, student.Id, Now);
        await NotificationSeed.EnrollAsync(connectionString, course.Id, quiet.Id, Now);
        await NotificationSeed.EnrollAsync(connectionString, course.Id, withdrawn.Id, Now, withdrawn: true);
        await NotificationSeed.EnrollAsync(connectionString, course.Id, inactive.Id, Now);

        await NotificationSeed.SaveAsync(connectionString, context =>
        {
            context.NotificationPreferences.Add(NotificationPreferences.Create(quiet.Id, false, Now));
            return Task.CompletedTask;
        });

        return (teacher.Id, course.Id, student.Id, student.Email!, quiet.Id);
    }

    private sealed class TeacherUser(Guid userId) : ICurrentUser
    {
        public Guid? UserId => userId;

        public bool IsAuthenticated => true;

        public IReadOnlyCollection<string> Roles => ["Teacher"];

        public bool IsInRole(string role) => role == "Teacher";
    }
}
