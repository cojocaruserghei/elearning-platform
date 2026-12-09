using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Enrollments.Exceptions;
using EducationPlatform.Application.Enrollments.UseCases.Commands.EnrollStudent;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Identity;
using EducationPlatform.Infrastructure.Persistence;
using EducationPlatform.Infrastructure.Persistence.Repositories;
using EducationPlatform.IntegrationTests.CourseInvitations;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.IntegrationTests.Enrollments;

/// <summary>
/// 002 against PostgreSQL: the unique index on (CourseId, StudentId) and its translation (FR-003, FR-004,
/// BR-005, Gap 9), the roster join with Identity (FR-009c), the teacher link (FR-009d), and the
/// <c>RemovedBy</c> column (FR-006c).
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class EnrollmentRepositoryTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task SaveChanges_SecondEnrollmentForSameCourseAndStudent_ThrowsDuplicateEnrollment()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var (courseId, _) = await SeedPublishedCourseAsync(connectionString);
        var studentId = await SeedUserAsync(connectionString, "Student");

        await using var first = PostgresFixture.CreateDbContext(connectionString);
        await using var second = PostgresFixture.CreateDbContext(connectionString);

        first.Enrollments.Add(Enrollment.Create(courseId, studentId, Now));
        second.Enrollments.Add(Enrollment.Create(courseId, studentId, Now));

        await first.SaveChangesAsync();

        await Assert.ThrowsAsync<DuplicateEnrollmentException>(() => second.SaveChangesAsync());

        await using var verify = PostgresFixture.CreateDbContext(connectionString);
        Assert.Equal(1, await verify.Enrollments.CountAsync(e => e.CourseId == courseId && e.StudentId == studentId));
    }

    [Fact]
    public async Task EnrollStudent_WhenAConcurrentRequestSavesFirst_ReturnsAlreadyEnrolled()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var (courseId, _) = await SeedPublishedCourseAsync(connectionString);
        var studentId = await SeedUserAsync(connectionString, "Student");

        await using var context = PostgresFixture.CreateDbContext(connectionString);

        // The other request enrolls after this handler checked for an existing enrollment.
        var unitOfWork = new BeforeSaveUnitOfWork(context, async () =>
        {
            await using var other = PostgresFixture.CreateDbContext(connectionString);
            other.Enrollments.Add(Enrollment.Create(courseId, studentId, Now));
            await other.SaveChangesAsync();
        });

        var handler = new EnrollStudentCommandHandler(
            new StudentUser(studentId),
            new CourseRepository(context),
            new EnrollmentRepository(context),
            new CourseInvitationRepository(context),
            new CourseSessionRepository(context),
            new DbAccountLookup(context),
            new NoEnrollmentNotifier(),
            unitOfWork,
            TimeProvider.System);

        var result = await handler.Handle(new EnrollStudentCommand(courseId), CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(EnrollStudentError.AlreadyEnrolled, result.Error);

        await using var verify = PostgresFixture.CreateDbContext(connectionString);
        Assert.Equal(1, await verify.Enrollments.CountAsync(e => e.CourseId == courseId && e.StudentId == studentId));
    }

    [Fact]
    public async Task GetRoster_JoinsIdentity_OrdersActiveFirstByName_AndReadsTheBlock()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var (courseId, teacherId) = await SeedPublishedCourseAsync(connectionString);
        var (otherCourseId, _) = await SeedPublishedCourseAsync(connectionString);
        var zed = await SeedUserAsync(connectionString, "Zed");
        var ana = await SeedUserAsync(connectionString, "Ana");
        var bob = await SeedUserAsync(connectionString, "Bob");

        await using (var context = PostgresFixture.CreateDbContext(connectionString))
        {
            context.Enrollments.Add(Enrollment.Create(courseId, zed, Now.AddDays(-3)));
            context.Enrollments.Add(Enrollment.Create(courseId, bob, Now.AddDays(-2)));
            var removed = Enrollment.Create(courseId, ana, Now.AddDays(-5));
            removed.RemoveByStaff(teacherId, Now.AddDays(-1));
            context.Enrollments.Add(removed);
            context.Enrollments.Add(Enrollment.Create(otherCourseId, ana, Now));
            await context.SaveChangesAsync();
        }

        await using var read = PostgresFixture.CreateDbContext(connectionString);
        var repository = new EnrollmentRepository(read);

        var (firstPage, totalCount) = await repository.GetRosterAsync(courseId, 1, 2);
        var (secondPage, _) = await repository.GetRosterAsync(courseId, 2, 2);

        Assert.Equal(3, totalCount);
        Assert.Equal(["Bob", "Zed"], firstPage.Select(entry => entry.DisplayName));
        Assert.All(firstPage, entry => Assert.Equal(EnrollmentStatus.Active, entry.Status));

        var blocked = Assert.Single(secondPage);
        Assert.Equal(ana, blocked.StudentId);
        Assert.Equal(EnrollmentStatus.Withdrawn, blocked.Status);
        Assert.Equal(Now.AddDays(-1), blocked.WithdrawnAt);
        Assert.True(blocked.IsBlocked);
        Assert.Equal($"ana-{ana:N}@example.test", blocked.Email);

        var stored = await read.Enrollments.SingleAsync(e => e.CourseId == courseId && e.StudentId == ana);
        Assert.Equal(teacherId, stored.RemovedBy);
    }

    [Fact]
    public async Task IsStudentLinkedToTeacher_CountsWithdrawnEnrollments_AndOnlyTheTeachersCourses()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var (courseId, teacherId) = await SeedPublishedCourseAsync(connectionString);
        var (_, otherTeacherId) = await SeedPublishedCourseAsync(connectionString);
        var studentId = await SeedUserAsync(connectionString, "Student");

        await using (var context = PostgresFixture.CreateDbContext(connectionString))
        {
            var enrollment = Enrollment.Create(courseId, studentId, Now.AddDays(-3));
            enrollment.Withdraw(Now);
            context.Enrollments.Add(enrollment);
            await context.SaveChangesAsync();
        }

        await using var read = PostgresFixture.CreateDbContext(connectionString);
        var repository = new EnrollmentRepository(read);

        Assert.True(await repository.IsStudentLinkedToTeacherAsync(studentId, teacherId));
        Assert.False(await repository.IsStudentLinkedToTeacherAsync(studentId, otherTeacherId));
    }

    [Fact]
    public async Task GetByStudent_IncludesTheCourseStatus()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var (courseId, _) = await SeedPublishedCourseAsync(connectionString);
        var studentId = await SeedUserAsync(connectionString, "Student");

        await using (var context = PostgresFixture.CreateDbContext(connectionString))
        {
            context.Enrollments.Add(Enrollment.Create(courseId, studentId, Now));
            (await context.Courses.SingleAsync(c => c.Id == courseId)).Archive(Now);
            await context.SaveChangesAsync();
        }

        await using var read = PostgresFixture.CreateDbContext(connectionString);
        var (items, totalCount) = await new EnrollmentRepository(read).GetByStudentAsync(studentId, 1, 20);

        Assert.Equal(1, totalCount);
        Assert.Equal(CourseStatus.Archived, Assert.Single(items).CourseStatus);
    }

    private static async Task<(Guid CourseId, Guid TeacherId)> SeedPublishedCourseAsync(string connectionString)
    {
        var teacherId = await SeedUserAsync(connectionString, "Teacher");

        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var course = Course.Create("Course", null, teacherId, Now.AddDays(-30));
        course.Publish(Now.AddDays(-20));
        context.Courses.Add(course);
        await context.SaveChangesAsync();

        return (course.Id, teacherId);
    }

    private static async Task<Guid> SeedUserAsync(string connectionString, string displayName)
    {
        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var id = Guid.NewGuid();
        var email = $"{displayName.ToLowerInvariant()}-{id:N}@example.test";

        context.Users.Add(new ApplicationUser
        {
            Id = id,
            UserName = email,
            Email = email,
            DisplayName = displayName
        });

        await context.SaveChangesAsync();
        return id;
    }

    private sealed class BeforeSaveUnitOfWork(
        EducationPlatformDbContext context,
        Func<Task> beforeSave) : IUnitOfWork
    {
        public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            await beforeSave();
            return await context.SaveChangesAsync(cancellationToken);
        }

        public void DiscardChanges() => context.DiscardChanges();

        public Task<T> ExecuteInTransactionAsync<T>(
            Func<CancellationToken, Task<T>> work,
            CancellationToken cancellationToken = default) =>
            context.ExecuteInTransactionAsync(work, cancellationToken);
    }

    private sealed class StudentUser(Guid userId) : ICurrentUser
    {
        public Guid? UserId => userId;

        public bool IsAuthenticated => true;

        public IReadOnlyCollection<string> Roles => ["Student"];

        public bool IsInRole(string role) => role == "Student";
    }

    // 025: this test is about the duplicate save, not the teacher's notification.
    private sealed class NoEnrollmentNotifier : IEnrollmentNotifier
    {
        public Task StudentEnrolledAsync(
            Course course,
            string? studentName,
            bool viaInvitation,
            CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
