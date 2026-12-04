using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Identity;
using EducationPlatform.Infrastructure.Persistence;
using EducationPlatform.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.IntegrationTests.Courses;

/// <summary>
/// 001 FR-006a against PostgreSQL: the xmin token on CourseSession makes "archive the course" and
/// "start a session" unable to both win, and archiving cancels Scheduled sessions in one save.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class CourseArchiveConcurrencyTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task SaveChanges_WhenSessionChangedAfterItWasRead_ThrowsConcurrencyConflict()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var (courseId, sessionId) = await SeedCourseWithScheduledSessionAsync(connectionString);

        await using var archiving = PostgresFixture.CreateDbContext(connectionString);
        await using var starting = PostgresFixture.CreateDbContext(connectionString);

        // The archive reads the session while it is still Scheduled.
        var archiveSessions = await new CourseSessionRepository(archiving)
            .GetByCourseForUpdateAsync(courseId);

        // Meanwhile the teacher starts it, and that save wins.
        var startedSession = await starting.CourseSessions.SingleAsync(s => s.Id == sessionId);
        startedSession.Start(Now);
        await starting.SaveChangesAsync();

        // The archive's cancellation is now based on a stale row.
        Assert.Single(archiveSessions).Cancel(Now);
        var course = await archiving.Courses.SingleAsync(c => c.Id == courseId);
        course.Archive(Now);

        await Assert.ThrowsAsync<ConcurrencyConflictException>(
            () => archiving.SaveChangesAsync());

        await using var verify = PostgresFixture.CreateDbContext(connectionString);
        Assert.Equal(
            CourseSessionStatus.Live,
            (await verify.CourseSessions.SingleAsync(s => s.Id == sessionId)).Status);
        Assert.Equal(
            CourseStatus.Published,
            (await verify.Courses.SingleAsync(c => c.Id == courseId)).Status);
    }

    [Fact]
    public async Task GetByCourseForUpdate_ReturnsTrackedSessions_SoCancellationsAreSaved()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var (courseId, sessionId) = await SeedCourseWithScheduledSessionAsync(connectionString);

        await using (var context = PostgresFixture.CreateDbContext(connectionString))
        {
            var sessions = await new CourseSessionRepository(context)
                .GetByCourseForUpdateAsync(courseId);

            Assert.Single(sessions).Cancel(Now);
            await context.SaveChangesAsync();
        }

        await using var verify = PostgresFixture.CreateDbContext(connectionString);
        Assert.Equal(
            CourseSessionStatus.Cancelled,
            (await verify.CourseSessions.SingleAsync(s => s.Id == sessionId)).Status);
    }

    [Fact]
    public async Task HasContent_IsTrueOnlyWhenTheCourseHasSessionsOrEnrollments()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var (courseWithSession, _) = await SeedCourseWithScheduledSessionAsync(connectionString);

        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var teacherId = (await context.Courses.SingleAsync(c => c.Id == courseWithSession)).TeacherId;

        var emptyCourse = Course.Create("Empty", null, teacherId, Now);
        context.Courses.Add(emptyCourse);
        await context.SaveChangesAsync();

        var repository = new CourseRepository(context);

        Assert.True(await repository.HasContentAsync(courseWithSession));
        Assert.False(await repository.HasContentAsync(emptyCourse.Id));

        repository.Remove(emptyCourse);
        await context.SaveChangesAsync();

        Assert.False(await context.Courses.AnyAsync(c => c.Id == emptyCourse.Id));
    }

    private static async Task<(Guid CourseId, Guid SessionId)> SeedCourseWithScheduledSessionAsync(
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

        var session = CourseSession.Create(
            course.Id,
            "Session",
            null,
            Now.AddDays(1),
            Now.AddDays(1).AddHours(1),
            Now.AddDays(-1));

        context.CourseSessions.Add(session);

        await context.SaveChangesAsync();

        return (course.Id, session.Id);
    }
}
