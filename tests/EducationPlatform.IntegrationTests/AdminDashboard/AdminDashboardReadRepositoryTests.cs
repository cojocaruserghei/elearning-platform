using EducationPlatform.Application.AdminDashboard;
using EducationPlatform.Application.AdminDashboard.Models;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Persistence;
using EducationPlatform.Infrastructure.Persistence.Repositories;
using EducationPlatform.IntegrationTests.Catalog;

namespace EducationPlatform.IntegrationTests.AdminDashboard;

/// <summary>028 against PostgreSQL: what each dashboard figure counts (research R2, R3).</summary>
[Collection(PostgresCollection.Name)]
public sealed class AdminDashboardReadRepositoryTests(PostgresFixture fixture)
{
    private const long Megabyte = 1024 * 1024;

    private static readonly DateTimeOffset Now = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);

    // The spec's US1 Independent Test.
    [Fact]
    public Task GetCounts_CountsThePlatform() => RunAsync(async (context, data) =>
    {
        var published = data.AddCourse("Published 1");
        for (var index = 2; index <= 5; index++)
        {
            data.AddCourse($"Published {index}");
        }

        for (var index = 1; index <= 3; index++)
        {
            data.AddCourse($"Draft {index}", CourseStatus.Draft);
        }

        data.AddCourse("Archived 1", CourseStatus.Archived);
        data.AddCourse("Archived 2", CourseStatus.Archived);

        for (var index = 0; index < 10; index++)
        {
            var student = data.AddStudent();
            if (index < 6)
            {
                data.Enroll(published, student);
            }
        }

        for (var index = 0; index < 4; index++)
        {
            data.AddReadyRecording(published, 30 * 60);
        }

        for (var index = 0; index < 7; index++)
        {
            data.AddMaterial(published, 2 * Megabyte);
        }

        await context.SaveChangesAsync();

        Assert.Equal(
            new DashboardCounts(3, 5, 2, 10, 6, 4, 2 * 60 * 60, 7, 14 * Megabyte),
            await Repository(context).GetCountsAsync());
    });

    [Fact]
    public Task GetCounts_EmptyPlatform_IsAllZero() => RunAsync(async (context, _) =>
    {
        await context.SaveChangesAsync();

        Assert.Equal(new DashboardCounts(0, 0, 0, 0, 0, 0, 0, 0, 0), await Repository(context).GetCountsAsync());
    });

    [Fact]
    public Task GetCounts_Students_AreActiveAndCountedOnce() => RunAsync(async (context, data) =>
    {
        var algebra = data.AddCourse("Algebra");
        var biology = data.AddCourse("Biology");

        var inTwoCourses = data.AddStudent();
        data.Enroll(algebra, inTwoCourses);
        data.Enroll(biology, inTwoCourses);

        data.Enroll(algebra, data.AddStudent()).Withdraw(Now);

        var reEnrolled = data.Enroll(algebra, data.AddStudent());
        reEnrolled.Withdraw(Now.AddDays(-2));
        reEnrolled.Reactivate(Now.AddDays(-1));

        data.Enroll(algebra, data.AddStudent(isActive: false));
        data.AddStudent(isActive: false);
        data.AddUser("Admin");
        await context.SaveChangesAsync();

        var counts = await Repository(context).GetCountsAsync();

        Assert.Equal(3, counts.ActiveStudents);
        Assert.Equal(2, counts.EnrolledStudents);
        Assert.Equal(1, counts.NotEnrolledStudents);
    });

    [Fact]
    public Task GetCounts_Recordings_OnlyWatchableOnes() => RunAsync(async (context, data) =>
    {
        var course = data.AddCourse("Algebra");
        data.AddReadyRecording(course, 600);
        data.AddReadyRecording(course, 900);
        data.AddReadyRecording(course, 100).Delete(Now);
        data.AddRecording(course);
        data.AddRecording(course).MarkProcessing();
        data.AddRecording(course).Fail("Egress failed", Now);
        await context.SaveChangesAsync();

        var counts = await Repository(context).GetCountsAsync();

        Assert.Equal(2, counts.ReadyRecordings);
        Assert.Equal(1500, counts.RecordedSeconds);
    });

    [Fact]
    public Task GetCounts_Documents_LeavesOutInfectedOnes() => RunAsync(async (context, data) =>
    {
        var course = data.AddCourse("Algebra");
        data.AddMaterial(course, 100);
        data.AddMaterial(course, 20, ScanStatus.Pending);
        data.AddMaterial(course, 3, ScanStatus.Infected);
        await context.SaveChangesAsync();

        var counts = await Repository(context).GetCountsAsync();

        Assert.Equal(2, counts.Documents);
        Assert.Equal(120, counts.DocumentBytes);
    });

    // The spec's US2 Independent Test.
    [Fact]
    public Task CourseEnrollments_GroupAndRankTheCourses() => RunAsync(async (context, data) =>
    {
        var second = data.AddCourseWithStudents("Zoology", 9);
        data.AddCourseWithStudents("Sixty", 60);
        data.AddCourseWithStudents("Twelve", 12);
        var first = data.AddCourseWithStudents("Botany", 9);
        data.AddCourseWithStudents("Five", 5);
        data.AddCourseWithStudents("Three", 3);
        data.AddCourseWithStudents("One", 1);
        data.AddCourse("Nobody");
        await context.SaveChangesAsync();

        var groups = CourseSizeGroups.Assign(await Repository(context).GetActiveEnrollmentCountsAsync());
        var top = await Repository(context).GetTopCoursesAsync(5);

        Assert.Equal([1, 5, 1, 1], groups.Select(group => group.CourseCount));
        Assert.Equal([60, 12, 9, 9, 5], top.Select(course => course.EnrolledStudents));
        Assert.Equal(["Sixty", "Twelve", "Botany", "Zoology", "Five"], top.Select(course => course.Title));
        Assert.Equal([first.Id, second.Id], top.Skip(2).Take(2).Select(course => course.CourseId));
        Assert.All(top, course => Assert.Equal("Maria Popescu", course.TeacherDisplayName));
        Assert.All(top, course => Assert.Equal(CourseStatus.Published, course.Status));
    });

    [Fact]
    public Task CourseEnrollments_CountActiveEnrollmentsOfPublishedAndArchivedCourses() =>
        RunAsync(async (context, data) =>
        {
            var course = data.AddCourse("Algebra");
            data.Enroll(course, data.AddStudent(isActive: false));
            data.Enroll(course, data.AddStudent()).Withdraw(Now);
            var reEnrolled = data.Enroll(course, data.AddStudent());
            reEnrolled.Withdraw(Now.AddDays(-2));
            reEnrolled.Reactivate(Now.AddDays(-1));

            var archived = data.AddCourse("Old course");
            data.Enroll(archived, data.AddStudent());
            archived.Archive(Now);

            // Unpublishing keeps the enrollments, but a Draft is in neither figure.
            var draft = data.AddCourse("Back to draft");
            data.Enroll(draft, data.AddStudent());
            draft.Unpublish(Now);
            await context.SaveChangesAsync();

            var counts = await Repository(context).GetActiveEnrollmentCountsAsync();
            var top = await Repository(context).GetTopCoursesAsync(5);

            Assert.Equal([1, 2], counts.Order());
            Assert.Equal([(course.Id, 2), (archived.Id, 1)], top.Select(row => (row.CourseId, row.EnrolledStudents)));
            Assert.Equal(CourseStatus.Archived, top[1].Status);
        });

    // The spec's US3 Independent Test.
    [Fact]
    public Task GetTrendCounts_CountsEachDay() => RunAsync(async (context, data) =>
    {
        var courses = Enumerable.Range(1, 5).Select(index => data.AddCourse($"Course {index}")).ToArray();
        var old = data.AddStudent();

        foreach (var course in courses)
        {
            data.Enroll(course, old, Now);
        }

        var tenDaysAgo = data.AddStudent(createdAt: Now.AddDays(-10));
        data.AddStudent(isActive: false, createdAt: Now.AddDays(-10));
        data.Enroll(courses[0], tenDaysAgo, Now.AddDays(-10)).Withdraw(Now);

        for (var index = 0; index < 3; index++)
        {
            data.AddStudent(createdAt: Now);
        }

        // Neither before the range nor for other roles.
        data.Enroll(courses[1], tenDaysAgo, Now.AddDays(-40));
        data.AddStudent(createdAt: Now.AddDays(-40));
        data.AddUser("Teacher", createdAt: Now);
        data.AddUser("Admin", createdAt: Now);
        await context.SaveChangesAsync();

        var periods = await TrendAsync(context, TrendRange.Last30Days, "UTC");

        Assert.Equal(30, periods.Count);
        Assert.Equal(new PeriodCount(new DateOnly(2026, 12, 11), 5, 3), periods[^1]);
        Assert.Equal(new PeriodCount(new DateOnly(2026, 12, 1), 1, 2), periods[19]);
        Assert.Equal(6, periods.Sum(period => period.Enrollments));
        Assert.Equal(5, periods.Sum(period => period.Registrations));
    });

    [Fact]
    public Task GetTrendCounts_GroupsWeeksFromMondayAndMonthsFromTheFirst() => RunAsync(async (context, data) =>
    {
        // Sunday's last second and Monday's first one; 30 November is the Monday of another week too.
        data.AddStudent(createdAt: new DateTimeOffset(2026, 12, 6, 23, 59, 59, TimeSpan.Zero));
        data.AddStudent(createdAt: new DateTimeOffset(2026, 12, 7, 0, 0, 0, TimeSpan.Zero));
        data.AddStudent(createdAt: new DateTimeOffset(2026, 11, 30, 10, 0, 0, TimeSpan.Zero));
        await context.SaveChangesAsync();

        var weeks = await TrendAsync(context, TrendRange.Last12Weeks, "UTC");
        var months = await TrendAsync(context, TrendRange.Last12Months, "UTC");

        Assert.Equal([2, 1], weeks.TakeLast(2).Select(week => week.Registrations));
        Assert.Equal([1, 2], months.TakeLast(2).Select(month => month.Registrations));
    });

    [Theory]
    [InlineData("Pacific/Kiritimati", 11)]
    [InlineData("Pacific/Pago_Pago", 10)]
    public Task GetTrendCounts_UsesTheDayInTheTimeZone(string timeZone, int day) => RunAsync(async (context, data) =>
    {
        data.Enroll(
            data.AddCourse("Algebra"),
            data.AddStudent(),
            new DateTimeOffset(2026, 12, 10, 23, 30, 0, TimeSpan.Zero));
        await context.SaveChangesAsync();

        var periods = await TrendAsync(context, TrendRange.Last30Days, timeZone);

        Assert.Equal(new DateOnly(2026, 12, day), Assert.Single(periods, period => period.Enrollments == 1).PeriodStart);
    });

    private static AdminDashboardReadRepository Repository(EducationPlatformDbContext context) => new(context);

    private static async Task<IReadOnlyList<PeriodCount>> TrendAsync(
        EducationPlatformDbContext context,
        TrendRange range,
        string timeZone)
    {
        var periods = TrendPeriods.Build(range, Now, TimeZoneInfo.FindSystemTimeZoneById(timeZone));
        var counts = await Repository(context).GetTrendCountsAsync(periods.Select(period => period.StartsAt).ToArray());

        return TrendPeriods.Fill(periods, counts);
    }

    private async Task RunAsync(Func<EducationPlatformDbContext, AdminDashboardData, Task> test)
    {
        var connectionString = await fixture.CreateDatabaseAsync();

        try
        {
            await using var context = PostgresFixture.CreateDbContext(connectionString);
            await test(context, new AdminDashboardData(context, Now));
        }
        finally
        {
            CatalogData.ClearPool(connectionString);
        }
    }
}
