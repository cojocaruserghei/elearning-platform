using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.StartCourseSession;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Identity;
using EducationPlatform.Infrastructure.Persistence;
using EducationPlatform.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.IntegrationTests.Courses;

/// <summary>
/// 001 FR-006a from the session side, against PostgreSQL: a session command that read the session before the
/// course was archived answers ConcurrentChange (409) instead of throwing (001 spec Gap 18).
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class CourseSessionArchiveRaceTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task StartSession_WhenCourseIsArchivedBeforeTheSave_ReturnsConcurrentChangeAndSavesNothing()
    {
        // Arrange
        var connectionString = await fixture.CreateDatabaseAsync();
        var (courseId, sessionId, teacherId) = await SeedCourseWithScheduledSessionAsync(connectionString);

        await using var starting = PostgresFixture.CreateDbContext(connectionString);

        // The archive saves after the handler has read the course and session, just before the handler saves.
        var unitOfWork = new ArchiveBeforeSaveUnitOfWork(starting, async () =>
        {
            await using var archiving = PostgresFixture.CreateDbContext(connectionString);
            var sessions = await new CourseSessionRepository(archiving).GetByCourseForUpdateAsync(courseId);
            foreach (var session in sessions)
            {
                session.Cancel(Now);
            }

            (await archiving.Courses.SingleAsync(c => c.Id == courseId)).Archive(Now);
            await archiving.SaveChangesAsync();
        });

        var handler = new StartCourseSessionCommandHandler(
            new TeacherUser(teacherId),
            new CourseRepository(starting),
            new CourseSessionRepository(starting),
            unitOfWork,
            TimeProvider.System,
            new LiveClassroomRepository(starting),
            new CourseInvitationRepository(starting),
            new NoOpJobScheduler(),
            new EnrollmentRepository(starting),
            new NoOpNotificationPublisher());

        // Act
        var result = await handler.Handle(
            new StartCourseSessionCommand(courseId, sessionId),
            CancellationToken.None);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(StartCourseSessionError.ConcurrentChange, result.Error);

        await using var verify = PostgresFixture.CreateDbContext(connectionString);
        Assert.Equal(
            CourseSessionStatus.Cancelled,
            (await verify.CourseSessions.SingleAsync(s => s.Id == sessionId)).Status);
        Assert.Equal(
            CourseStatus.Archived,
            (await verify.Courses.SingleAsync(c => c.Id == courseId)).Status);
        Assert.False(await verify.LiveClassrooms.AnyAsync(c => c.CourseSessionId == sessionId));
    }

    private static async Task<(Guid CourseId, Guid SessionId, Guid TeacherId)> SeedCourseWithScheduledSessionAsync(
        string connectionString)
    {
        await using var context = PostgresFixture.CreateDbContext(connectionString);

        var teacher = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = $"teacher-{Guid.NewGuid():N}@example.test",
            Email = $"teacher-{Guid.NewGuid():N}@example.test",
            DisplayName = "Teacher"
        };

        context.Users.Add(teacher);

        var course = Course.Create("Course", null, teacher.Id, Now.AddDays(-1));
        course.Publish(Now.AddHours(-2));
        context.Courses.Add(course);

        // The handler runs on the real clock, so the session must be inside its start window (003 FR-005a).
        var startsAt = DateTimeOffset.UtcNow.AddMinutes(5);
        var session = CourseSession.Create(
            course.Id,
            "Session",
            null,
            startsAt,
            startsAt.AddHours(1),
            Now.AddDays(-1));

        context.CourseSessions.Add(session);

        await context.SaveChangesAsync();

        return (course.Id, session.Id, teacher.Id);
    }

    private sealed class ArchiveBeforeSaveUnitOfWork(
        EducationPlatformDbContext context,
        Func<Task> archive) : IUnitOfWork
    {
        public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            await archive();
            return await context.SaveChangesAsync(cancellationToken);
        }

        public void DiscardChanges() => context.DiscardChanges();

        public Task<T> ExecuteInTransactionAsync<T>(
            Func<CancellationToken, Task<T>> work,
            CancellationToken cancellationToken = default) =>
            context.ExecuteInTransactionAsync(work, cancellationToken);
    }

    private sealed class TeacherUser(Guid userId) : ICurrentUser
    {
        public Guid? UserId => userId;

        public bool IsAuthenticated => true;

        public IReadOnlyCollection<string> Roles => ["Teacher"];

        public bool IsInRole(string role) => role == "Teacher";
    }
}
