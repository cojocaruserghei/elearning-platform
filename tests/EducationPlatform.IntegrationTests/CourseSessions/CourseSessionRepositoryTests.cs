using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseSessions.DTO;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.StartCourseSession;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Identity;
using EducationPlatform.Infrastructure.Persistence;
using EducationPlatform.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.IntegrationTests.CourseSessions;

/// <summary>
/// 003 against PostgreSQL (Gap 12): the "my sessions" joins (Active-enrollment filter, course title, teacher
/// name, live classroom, range and statuses; 010's taught-and-enrolled union), the overlap query (FR-003b),
/// the change reason column (FR-014), and Start saving the session and its classroom together (FR-006).
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class CourseSessionRepositoryTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);
    private static readonly CourseSessionRange Week = new(Now, Now.AddDays(7), []);

    [Fact]
    public async Task GetForUser_Enrolled_ReturnsOnlyActiveEnrollmentsInTheRange_WithCourseAndTeacher_OrderedByStart()
    {
        // Arrange
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var teacher = AddUser(context, "Ana Teacher");
        var student = AddUser(context, "Student");
        var enrolled = AddCourse(context, "Algebra", teacher.Id);
        var withdrawn = AddCourse(context, "Biology", teacher.Id);
        var removed = AddCourse(context, "Geography", teacher.Id);
        var notEnrolled = AddCourse(context, "Chemistry", teacher.Id);

        context.Enrollments.Add(Enrollment.Create(enrolled.Id, student.Id, Now.AddDays(-5)));
        var withdrawnEnrollment = Enrollment.Create(withdrawn.Id, student.Id, Now.AddDays(-5));
        withdrawnEnrollment.Withdraw(Now.AddDays(-1));
        context.Enrollments.Add(withdrawnEnrollment);
        var removedEnrollment = Enrollment.Create(removed.Id, student.Id, Now.AddDays(-5));
        removedEnrollment.RemoveByStaff(teacher.Id, Now.AddDays(-1));
        context.Enrollments.Add(removedEnrollment);

        var later = AddSession(context, enrolled.Id, Now.AddDays(2));
        var sooner = AddSession(context, enrolled.Id, Now.AddDays(1));
        AddSession(context, enrolled.Id, Now.AddDays(8)); // after the range
        AddSession(context, enrolled.Id, Now.AddDays(-1)); // before the range
        AddSession(context, withdrawn.Id, Now.AddDays(1));
        AddSession(context, removed.Id, Now.AddDays(1));
        AddSession(context, notEnrolled.Id, Now.AddDays(1));
        await context.SaveChangesAsync();

        // Act
        await using var read = PostgresFixture.CreateDbContext(connectionString);
        var result = await new CourseSessionRepository(read).GetForUserWithCoursesAsync(
            student.Id,
            includeTaught: false,
            includeEnrolled: true,
            Week);

        // Assert
        Assert.Equal([sooner.Id, later.Id], result.Select(item => item.Session.Id));
        Assert.All(result, item =>
        {
            Assert.Equal("Algebra", item.CourseTitle);
            Assert.Equal(teacher.Id, item.TeacherId);
            Assert.Equal("Ana Teacher", item.TeacherDisplayName);
            Assert.Null(item.LiveClassroomId);
        });
    }

    [Fact]
    public async Task GetLivePage_ReturnsLiveSessionsWithAnOpenClassroom_OrderedByStartedAt_Paged()
    {
        // Arrange (016 research R1, R2)
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var teacher = AddUser(context, "Ana Teacher");
        var unnamed = AddUser(context, string.Empty);
        var algebra = AddCourse(context, "Algebra", teacher.Id);
        var biology = AddCourse(context, "Biology", unnamed.Id);

        // Started second, but scheduled first: ordering follows when it went live.
        var later = AddSession(context, algebra.Id, Now);
        later.Start(Now.AddMinutes(20));
        var laterClassroom = LiveClassroom.Create(later.Id, Now.AddMinutes(20));
        var earlier = AddSession(context, biology.Id, Now.AddHours(1));
        earlier.Start(Now.AddMinutes(5));
        var earlierClassroom = LiveClassroom.Create(earlier.Id, Now.AddMinutes(5));
        context.LiveClassrooms.AddRange(laterClassroom, earlierClassroom);

        var ended = AddSession(context, algebra.Id, Now.AddHours(-3));
        ended.Start(Now.AddHours(-3));
        var endedClassroom = LiveClassroom.Create(ended.Id, Now.AddHours(-3));
        endedClassroom.Close(Now.AddHours(-2));
        ended.Complete(Now.AddHours(-2));
        context.LiveClassrooms.Add(endedClassroom);
        AddSession(context, algebra.Id, Now.AddDays(1)); // Scheduled
        await context.SaveChangesAsync();

        // Act
        await using var read = PostgresFixture.CreateDbContext(connectionString);
        var repository = new CourseSessionRepository(read);
        var (all, total) = await repository.GetLivePageAsync(1, 20);
        var (secondPage, secondTotal) = await repository.GetLivePageAsync(2, 1);

        // Assert
        Assert.Equal(2, total);
        Assert.Equal([earlier.Id, later.Id], all.Select(item => item.SessionId));

        var first = all[0];
        Assert.Equal(biology.Id, first.CourseId);
        Assert.Equal("Biology", first.CourseTitle);
        Assert.Equal("Lesson", first.SessionTitle);
        Assert.Equal(unnamed.Id, first.TeacherId);
        Assert.Null(first.TeacherDisplayName);
        Assert.Equal(Now.AddHours(1), first.ScheduledStartsAt);
        Assert.Equal(Now.AddHours(2), first.ScheduledEndsAt);
        Assert.Equal(Now.AddMinutes(5), first.StartedAt);
        Assert.Equal(earlierClassroom.Id, first.LiveClassroomId);
        Assert.Equal("Ana Teacher", all[1].TeacherDisplayName);

        Assert.Equal(2, secondTotal);
        Assert.Equal(later.Id, Assert.Single(secondPage).SessionId);
    }

    [Fact]
    public async Task GetClassroomSummaries_ReturnsTheClassroomOfStartedSessions_AndWhetherTheyHaveChat()
    {
        // Arrange (017 data-model.md "Course session list item")
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var teacher = AddUser(context, "Ana Teacher");
        var algebra = AddCourse(context, "Algebra", teacher.Id);
        var other = AddCourse(context, "Other", teacher.Id);

        var live = AddSession(context, algebra.Id, Now);
        live.Start(Now);
        var liveClassroom = LiveClassroom.Create(live.Id, Now);
        var completed = AddSession(context, algebra.Id, Now.AddHours(-3));
        completed.Start(Now.AddHours(-3));
        var completedClassroom = LiveClassroom.Create(completed.Id, Now.AddHours(-3));
        completedClassroom.Close(Now.AddHours(-2));
        completed.Complete(Now.AddHours(-2));
        var scheduled = AddSession(context, algebra.Id, Now.AddDays(1));
        var otherLive = AddSession(context, other.Id, Now);
        otherLive.Start(Now);
        context.LiveClassrooms.AddRange(liveClassroom, completedClassroom, LiveClassroom.Create(otherLive.Id, Now));
        context.ClassroomMessages.Add(
            ClassroomMessage.Create(completedClassroom.Id, teacher.Id, "Ana Teacher", "Hello", Now.AddHours(-3)));
        await context.SaveChangesAsync();

        // Act
        await using var read = PostgresFixture.CreateDbContext(connectionString);
        var summaries = await new CourseSessionRepository(read).GetClassroomSummariesAsync(algebra.Id);

        // Assert
        Assert.Equal(2, summaries.Count);
        var bySession = summaries.ToDictionary(summary => summary.SessionId);
        Assert.Equal(liveClassroom.Id, bySession[live.Id].ClassroomId);
        Assert.False(bySession[live.Id].HasChat);
        Assert.Equal(completedClassroom.Id, bySession[completed.Id].ClassroomId);
        Assert.True(bySession[completed.Id].HasChat);
        Assert.False(bySession.ContainsKey(scheduled.Id));
    }

    [Fact]
    public async Task LiveClassroomRepository_GetOpenByCourseId_ReturnsOnlyOpenClassroomsOfTheCourse()
    {
        // Arrange (017 research R6)
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var teacher = AddUser(context, "Ana Teacher");
        var algebra = AddCourse(context, "Algebra", teacher.Id);
        var other = AddCourse(context, "Other", teacher.Id);

        var live = AddSession(context, algebra.Id, Now);
        live.Start(Now);
        var open = LiveClassroom.Create(live.Id, Now);
        var completed = AddSession(context, algebra.Id, Now.AddHours(-3));
        completed.Start(Now.AddHours(-3));
        var closed = LiveClassroom.Create(completed.Id, Now.AddHours(-3));
        closed.Close(Now.AddHours(-2));
        completed.Complete(Now.AddHours(-2));
        var otherLive = AddSession(context, other.Id, Now);
        otherLive.Start(Now);
        context.LiveClassrooms.AddRange(open, closed, LiveClassroom.Create(otherLive.Id, Now));
        await context.SaveChangesAsync();

        // Act
        await using var read = PostgresFixture.CreateDbContext(connectionString);
        var classrooms = await new LiveClassroomRepository(read).GetOpenByCourseIdAsync(algebra.Id);

        // Assert
        var only = Assert.Single(classrooms);
        Assert.Equal(open.Id, only.Id);
    }

    [Fact]
    public async Task GetForUser_Taught_ReturnsOwnCourses_WithStatusFilterAndLiveClassroom()
    {
        // Arrange
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var teacher = AddUser(context, "Ana Teacher");
        var otherTeacher = AddUser(context, "Other Teacher");
        var own = AddCourse(context, "Algebra", teacher.Id);
        var other = AddCourse(context, "Biology", otherTeacher.Id);

        var live = AddSession(context, own.Id, Now.AddHours(1));
        live.Start(Now.AddHours(1));
        var classroom = LiveClassroom.Create(live.Id, Now.AddHours(1));
        context.LiveClassrooms.Add(classroom);
        AddSession(context, own.Id, Now.AddDays(1)); // Scheduled, filtered out by status
        AddSession(context, other.Id, Now.AddHours(1)).Start(Now.AddHours(1));
        await context.SaveChangesAsync();

        // Act
        await using var read = PostgresFixture.CreateDbContext(connectionString);
        var result = await new CourseSessionRepository(read).GetForUserWithCoursesAsync(
            teacher.Id,
            includeTaught: true,
            includeEnrolled: false,
            Week with { Statuses = [CourseSessionStatus.Live] });

        // Assert
        var item = Assert.Single(result);
        Assert.Equal(live.Id, item.Session.Id);
        Assert.Equal(classroom.Id, item.LiveClassroomId);
        Assert.Equal(teacher.Id, item.TeacherId);

        var all = await new CourseSessionRepository(read).GetAllWithCoursesAsync(Week);
        Assert.Equal(3, all.Count);

        var allLive = await new CourseSessionRepository(read).GetAllWithCoursesAsync(
            Week with { Statuses = [CourseSessionStatus.Live] });
        Assert.Equal(2, allLive.Count);
    }

    [Fact]
    public async Task GetForUser_TaughtAndEnrolled_ReturnsTheUnion_EachSessionOnce_WithSeveralStatuses()
    {
        // Arrange: the user teaches Algebra and is enrolled in Algebra (an old enrollment) and Physics.
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var user = AddUser(context, "Dana Both");
        var otherTeacher = AddUser(context, "Ion Teacher");
        var taught = AddCourse(context, "Algebra", user.Id);
        var attended = AddCourse(context, "Physics", otherTeacher.Id);
        var unrelated = AddCourse(context, "Chemistry", otherTeacher.Id);
        context.Enrollments.Add(Enrollment.Create(taught.Id, user.Id, Now.AddDays(-5)));
        context.Enrollments.Add(Enrollment.Create(attended.Id, user.Id, Now.AddDays(-5)));

        var taughtScheduled = AddSession(context, taught.Id, Now.AddDays(1));
        var attendedLive = AddSession(context, attended.Id, Now.AddHours(2));
        attendedLive.Start(Now.AddHours(2));
        AddSession(context, attended.Id, Now.AddDays(3)).Cancel(Now, "Holiday");
        AddSession(context, unrelated.Id, Now.AddDays(1));
        await context.SaveChangesAsync();

        // Act
        await using var read = PostgresFixture.CreateDbContext(connectionString);
        var repository = new CourseSessionRepository(read);
        var upcoming = await repository.GetForUserWithCoursesAsync(
            user.Id,
            includeTaught: true,
            includeEnrolled: true,
            Week with { Statuses = [CourseSessionStatus.Scheduled, CourseSessionStatus.Live] });
        var everything = await repository.GetForUserWithCoursesAsync(user.Id, true, true, Week);
        var neither = await repository.GetForUserWithCoursesAsync(user.Id, false, false, Week);

        // Assert
        Assert.Equal([attendedLive.Id, taughtScheduled.Id], upcoming.Select(item => item.Session.Id));
        Assert.Equal([otherTeacher.Id, user.Id], upcoming.Select(item => item.TeacherId));
        Assert.Equal(3, everything.Count);
        Assert.Empty(neither);
    }

    [Fact]
    public async Task HasOverlappingSession_ChecksScheduledAndLiveSessionsOfTheTeachersCourses()
    {
        // Arrange: the teacher has 10:00–11:00 in one course and 12:00–13:00 (cancelled) in another.
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var teacher = AddUser(context, "Ana Teacher");
        var otherTeacher = AddUser(context, "Other Teacher");
        var first = AddCourse(context, "Algebra", teacher.Id);
        var second = AddCourse(context, "Biology", teacher.Id);
        var otherCourse = AddCourse(context, "Chemistry", otherTeacher.Id);
        var start = Now.AddDays(1);
        var booked = AddSession(context, first.Id, start);
        AddSession(context, second.Id, start.AddHours(2)).Cancel(Now, "Holiday");
        AddSession(context, otherCourse.Id, start.AddHours(4));
        await context.SaveChangesAsync();

        var repository = new CourseSessionRepository(context);

        // Act + Assert
        Assert.True(await repository.HasOverlappingSessionAsync(teacher.Id, start.AddMinutes(30), start.AddMinutes(90), null));
        Assert.True(await repository.HasOverlappingSessionAsync(teacher.Id, start.AddMinutes(-30), start.AddMinutes(1), null));
        Assert.False(await repository.HasOverlappingSessionAsync(teacher.Id, start.AddHours(1), start.AddHours(2), null)); // back-to-back
        Assert.False(await repository.HasOverlappingSessionAsync(teacher.Id, start.AddHours(-1), start, null)); // back-to-back
        Assert.False(await repository.HasOverlappingSessionAsync(teacher.Id, start.AddHours(2), start.AddHours(3), null)); // cancelled
        Assert.False(await repository.HasOverlappingSessionAsync(teacher.Id, start.AddHours(4), start.AddHours(5), null)); // other teacher
        Assert.False(await repository.HasOverlappingSessionAsync(teacher.Id, start.AddMinutes(30), start.AddMinutes(90), booked.Id)); // itself
    }

    [Fact]
    public async Task StartSession_SavesTheSessionAndItsClassroomTogether()
    {
        // Arrange
        var connectionString = await fixture.CreateDatabaseAsync();
        Guid courseId, sessionId, teacherId;
        await using (var seed = PostgresFixture.CreateDbContext(connectionString))
        {
            var teacher = AddUser(seed, "Ana Teacher");
            var course = AddCourse(seed, "Algebra", teacher.Id);
            var session = AddSession(seed, course.Id, DateTimeOffset.UtcNow.AddMinutes(5));
            await seed.SaveChangesAsync();
            (courseId, sessionId, teacherId) = (course.Id, session.Id, teacher.Id);
        }

        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var handler = new StartCourseSessionCommandHandler(
            new TeacherUser(teacherId),
            new CourseRepository(context),
            new CourseSessionRepository(context),
            context,
            TimeProvider.System,
            new LiveClassroomRepository(context),
            new CourseInvitationRepository(context),
            new NoOpJobScheduler(),
            new EnrollmentRepository(context),
            new NoOpNotificationPublisher());

        // Act
        var result = await handler.Handle(new StartCourseSessionCommand(courseId, sessionId), CancellationToken.None);

        // Assert
        Assert.True(result.Succeeded);
        await using var verify = PostgresFixture.CreateDbContext(connectionString);
        Assert.Equal(CourseSessionStatus.Live, (await verify.CourseSessions.SingleAsync(s => s.Id == sessionId)).Status);
        var classroom = await verify.LiveClassrooms.SingleAsync(c => c.CourseSessionId == sessionId);
        Assert.Equal(LiveClassroomStatus.Open, classroom.Status);
    }

    [Fact]
    public async Task LastChangeReason_IsStored()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        Guid sessionId;
        await using (var context = PostgresFixture.CreateDbContext(connectionString))
        {
            var teacher = AddUser(context, "Ana Teacher");
            var course = AddCourse(context, "Algebra", teacher.Id);
            var session = AddSession(context, course.Id, Now.AddDays(1));
            session.Reschedule(Now.AddDays(2), Now.AddDays(2).AddHours(1), Now, new string('r', CourseSession.MaxChangeReasonLength));
            await context.SaveChangesAsync();
            sessionId = session.Id;
        }

        await using var verify = PostgresFixture.CreateDbContext(connectionString);
        Assert.Equal(
            CourseSession.MaxChangeReasonLength,
            (await verify.CourseSessions.SingleAsync(s => s.Id == sessionId)).LastChangeReason!.Length);
    }

    private static ApplicationUser AddUser(EducationPlatformDbContext context, string displayName)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = $"user-{Guid.NewGuid():N}@example.test",
            Email = $"user-{Guid.NewGuid():N}@example.test",
            DisplayName = displayName
        };
        context.Users.Add(user);
        return user;
    }

    private static Course AddCourse(EducationPlatformDbContext context, string title, Guid teacherId)
    {
        var course = Course.Create(title, null, teacherId, Now.AddDays(-30));
        course.Publish(Now.AddDays(-29));
        context.Courses.Add(course);
        return course;
    }

    private static CourseSession AddSession(EducationPlatformDbContext context, Guid courseId, DateTimeOffset startsAt)
    {
        var session = CourseSession.Create(courseId, "Lesson", null, startsAt, startsAt.AddHours(1), Now.AddDays(-10));
        context.CourseSessions.Add(session);
        return session;
    }

    private sealed class TeacherUser(Guid userId) : ICurrentUser
    {
        public Guid? UserId => userId;

        public bool IsAuthenticated => true;

        public IReadOnlyCollection<string> Roles => ["Teacher"];

        public bool IsInRole(string role) => role == "Teacher";
    }
}
