using EducationPlatform.Application.Courses.Models;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Identity;
using EducationPlatform.Infrastructure.Persistence;
using EducationPlatform.Infrastructure.Persistence.Repositories;

namespace EducationPlatform.IntegrationTests.Courses;

/// <summary>
/// 001 FR-009 and FR-010 against PostgreSQL: ordering, paging, the teacher filter, and student
/// visibility (Published, or an Active enrollment).
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class CourseRepositoryTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task GetPage_OrdersNewestFirstWithIdAsTieBreaker()
    {
        var connectionString = await fixture.CreateDatabaseAsync();

        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var teacher = AddUser(context);

        var oldest = AddCourse(context, teacher.Id, Now.AddHours(-2));
        var tiedA = AddCourse(context, teacher.Id, Now);
        var tiedB = AddCourse(context, teacher.Id, Now);
        await context.SaveChangesAsync();

        var repository = new CourseRepository(context);
        var (items, totalCount) = await repository.GetPageAsync(null, null, CourseListFilter.None, 1, 10);

        Assert.Equal(3, totalCount);
        Assert.Equal(oldest.Id, items[^1].Course.Id);

        // The two courses created at the same moment come first, and the Id tie-breaker keeps their
        // order stable, so paging one at a time returns each exactly once. (PostgreSQL orders uuids
        // differently from .NET's Guid.CompareTo, so the test checks stability rather than a fixed order.)
        var (pageOne, _) = await repository.GetPageAsync(null, null, CourseListFilter.None, 1, 1);
        var (pageTwo, _) = await repository.GetPageAsync(null, null, CourseListFilter.None, 2, 1);

        Assert.Equal(items[0].Course.Id, Assert.Single(pageOne).Course.Id);
        Assert.Equal(items[1].Course.Id, Assert.Single(pageTwo).Course.Id);
        Assert.Equal(
            new[] { tiedA.Id, tiedB.Id }.Order(),
            new[] { pageOne[0].Course.Id, pageTwo[0].Course.Id }.Order());
    }

    [Fact]
    public async Task GetPage_ReturnsTheRequestedSliceAndTheFullTotal()
    {
        var connectionString = await fixture.CreateDatabaseAsync();

        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var teacher = AddUser(context);

        var courses = Enumerable.Range(0, 5)
            .Select(minutes => AddCourse(context, teacher.Id, Now.AddMinutes(minutes)))
            .ToList();

        await context.SaveChangesAsync();

        var repository = new CourseRepository(context);
        var newestFirst = courses.OrderByDescending(course => course.CreatedAt).Select(course => course.Id).ToList();

        var (firstPage, firstTotal) = await repository.GetPageAsync(null, null, CourseListFilter.None, 1, 2);
        var (lastPage, lastTotal) = await repository.GetPageAsync(null, null, CourseListFilter.None, 3, 2);
        var (pastTheEnd, pastTotal) = await repository.GetPageAsync(null, null, CourseListFilter.None, 4, 2);

        Assert.Equal(newestFirst.Take(2), firstPage.Select(item => item.Course.Id));
        Assert.Equal(newestFirst.Skip(4), lastPage.Select(item => item.Course.Id));
        Assert.Empty(pastTheEnd);
        Assert.All([firstTotal, lastTotal, pastTotal], total => Assert.Equal(5, total));
    }

    [Fact]
    public async Task GetPage_TeacherFilter_ReturnsOnlyThatTeachersCoursesInEveryStatus()
    {
        var connectionString = await fixture.CreateDatabaseAsync();

        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var teacher = AddUser(context);
        var otherTeacher = AddUser(context);

        var draft = AddCourse(context, teacher.Id, Now);
        var published = AddCourse(context, teacher.Id, Now.AddMinutes(1), CourseStatus.Published);
        var archived = AddCourse(context, teacher.Id, Now.AddMinutes(2), CourseStatus.Archived);
        AddCourse(context, otherTeacher.Id, Now.AddMinutes(3), CourseStatus.Published);
        await context.SaveChangesAsync();

        var (items, totalCount) = await new CourseRepository(context)
            .GetPageAsync(teacher.Id, null, CourseListFilter.None, 1, 10);

        Assert.Equal(3, totalCount);
        Assert.Equal(
            new[] { draft.Id, published.Id, archived.Id }.Order(),
            items.Select(item => item.Course.Id).Order());
    }

    [Fact]
    public async Task GetPage_StudentFilter_ReturnsPublishedCoursesAndActiveEnrollmentsOnly()
    {
        var connectionString = await fixture.CreateDatabaseAsync();

        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var teacher = AddUser(context);
        var student = AddUser(context);
        var otherStudent = AddUser(context);

        var published = AddCourse(context, teacher.Id, Now, CourseStatus.Published);
        var unpublishedEnrolled = AddCourse(context, teacher.Id, Now.AddMinutes(1), CourseStatus.Published);
        var archivedEnrolled = AddCourse(context, teacher.Id, Now.AddMinutes(2), CourseStatus.Published);
        var draftWithdrawn = AddCourse(context, teacher.Id, Now.AddMinutes(3), CourseStatus.Published);
        var draftOtherStudent = AddCourse(context, teacher.Id, Now.AddMinutes(4), CourseStatus.Published);
        var draftNotEnrolled = AddCourse(context, teacher.Id, Now.AddMinutes(5));

        // Enroll while the courses are Published, then take them out of Published.
        context.Enrollments.Add(Enrollment.Create(unpublishedEnrolled.Id, student.Id, Now));
        context.Enrollments.Add(Enrollment.Create(archivedEnrolled.Id, student.Id, Now));
        context.Enrollments.Add(Enrollment.Create(draftOtherStudent.Id, otherStudent.Id, Now));

        var withdrawn = Enrollment.Create(draftWithdrawn.Id, student.Id, Now);
        withdrawn.Withdraw(Now.AddMinutes(10));
        context.Enrollments.Add(withdrawn);

        unpublishedEnrolled.Unpublish(Now.AddMinutes(20));
        archivedEnrolled.Archive(Now.AddMinutes(20));
        draftWithdrawn.Unpublish(Now.AddMinutes(20));
        draftOtherStudent.Unpublish(Now.AddMinutes(20));

        await context.SaveChangesAsync();

        var repository = new CourseRepository(context);

        var (items, totalCount) = await repository.GetPageAsync(null, student.Id, CourseListFilter.None, 1, 10);

        Assert.Equal(3, totalCount);
        Assert.Equal(
            new[] { archivedEnrolled.Id, unpublishedEnrolled.Id, published.Id },
            items.Select(item => item.Course.Id));

        var (otherItems, _) = await repository.GetPageAsync(null, otherStudent.Id, CourseListFilter.None, 1, 10);

        Assert.Equal(
            new[] { draftOtherStudent.Id, published.Id },
            otherItems.Select(item => item.Course.Id));

        Assert.DoesNotContain(draftNotEnrolled.Id, items.Select(item => item.Course.Id));
        Assert.DoesNotContain(draftWithdrawn.Id, items.Select(item => item.Course.Id));
    }

    [Fact]
    public async Task GetPage_ListFilter_MatchesTitleLiterallyStatusAndTeacher_AndNamesTheTeacher()
    {
        var connectionString = await fixture.CreateDatabaseAsync();

        await using var context = PostgresFixture.CreateDbContext(connectionString);

        var now = new DateTimeOffset(2026, 12, 6, 9, 0, 0, TimeSpan.Zero);
        var teacher = AddUser(context);
        teacher.DisplayName = "Ana Popescu";
        var otherTeacher = AddUser(context);
        var unnamedTeacher = AddUser(context);
        unnamedTeacher.DisplayName = string.Empty;

        var algebra = Course.Create("Algebra I", null, teacher.Id, now);
        var percent = Course.Create("100% Algebra_2", null, teacher.Id, now.AddMinutes(1));
        percent.Publish(now.AddMinutes(1));
        var history = Course.Create("History", null, otherTeacher.Id, now.AddMinutes(2));
        var orphan = Course.Create("Algebra without a teacher name", null, unnamedTeacher.Id, now.AddMinutes(3));

        context.Courses.AddRange(algebra, percent, history, orphan);
        await context.SaveChangesAsync();

        var repository = new CourseRepository(context);

        // Case-insensitive, anywhere in the title.
        var (bySearch, searchTotal) = await repository.GetPageAsync(
            null, null, new CourseListFilter("ALGEBRA", null, null), 1, 10);

        Assert.Equal(3, searchTotal);
        Assert.Equal(
            new[] { algebra.Id, percent.Id, orphan.Id }.Order(),
            bySearch.Select(item => item.Course.Id).Order());

        // % and _ are matched literally.
        var (byPercent, _) = await repository.GetPageAsync(
            null, null, new CourseListFilter("0% algebra_", null, null), 1, 10);

        Assert.Equal(percent.Id, Assert.Single(byPercent).Course.Id);

        var (byUnderscore, _) = await repository.GetPageAsync(
            null, null, new CourseListFilter("a_g", null, null), 1, 10);

        Assert.Empty(byUnderscore);

        // Status and teacher combine with the search (AND).
        var (combined, combinedTotal) = await repository.GetPageAsync(
            null, null, new CourseListFilter("algebra", CourseStatus.Draft, teacher.Id), 1, 10);

        Assert.Equal(1, combinedTotal);
        var item = Assert.Single(combined);
        Assert.Equal(algebra.Id, item.Course.Id);
        Assert.Equal("Ana Popescu", item.TeacherDisplayName);

        // A teacher without a display name is listed as null (the UI shows "Unknown teacher").
        var (orphans, _) = await repository.GetPageAsync(
            null, null, new CourseListFilter("without", null, null), 1, 10);

        Assert.Null(Assert.Single(orphans).TeacherDisplayName);
    }

    private static ApplicationUser AddUser(EducationPlatformDbContext context)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = $"user-{Guid.NewGuid():N}@example.test",
            Email = $"user-{Guid.NewGuid():N}@example.test",
            DisplayName = "User"
        };

        context.Users.Add(user);

        return user;
    }

    private static Course AddCourse(
        EducationPlatformDbContext context,
        Guid teacherId,
        DateTimeOffset createdAt,
        CourseStatus status = CourseStatus.Draft)
    {
        var course = Course.Create($"Course {createdAt:HHmmss}", null, teacherId, createdAt);

        if (status == CourseStatus.Published)
        {
            course.Publish(createdAt);
        }
        else if (status == CourseStatus.Archived)
        {
            course.Archive(createdAt);
        }

        context.Courses.Add(course);

        return course;
    }
}
