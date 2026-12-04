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
        var (items, totalCount) = await repository.GetPageAsync(null, null, 1, 10);

        Assert.Equal(3, totalCount);
        Assert.Equal(oldest.Id, items[^1].Id);

        // The two courses created at the same moment come first, and the Id tie-breaker keeps their
        // order stable, so paging one at a time returns each exactly once. (PostgreSQL orders uuids
        // differently from .NET's Guid.CompareTo, so the test checks stability rather than a fixed order.)
        var (pageOne, _) = await repository.GetPageAsync(null, null, 1, 1);
        var (pageTwo, _) = await repository.GetPageAsync(null, null, 2, 1);

        Assert.Equal(items[0].Id, Assert.Single(pageOne).Id);
        Assert.Equal(items[1].Id, Assert.Single(pageTwo).Id);
        Assert.Equal(
            new[] { tiedA.Id, tiedB.Id }.Order(),
            new[] { pageOne[0].Id, pageTwo[0].Id }.Order());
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

        var (firstPage, firstTotal) = await repository.GetPageAsync(null, null, 1, 2);
        var (lastPage, lastTotal) = await repository.GetPageAsync(null, null, 3, 2);
        var (pastTheEnd, pastTotal) = await repository.GetPageAsync(null, null, 4, 2);

        Assert.Equal(newestFirst.Take(2), firstPage.Select(course => course.Id));
        Assert.Equal(newestFirst.Skip(4), lastPage.Select(course => course.Id));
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
            .GetPageAsync(teacher.Id, null, 1, 10);

        Assert.Equal(3, totalCount);
        Assert.Equal(
            new[] { draft.Id, published.Id, archived.Id }.Order(),
            items.Select(course => course.Id).Order());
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

        var (items, totalCount) = await repository.GetPageAsync(null, student.Id, 1, 10);

        Assert.Equal(3, totalCount);
        Assert.Equal(
            new[] { archivedEnrolled.Id, unpublishedEnrolled.Id, published.Id },
            items.Select(course => course.Id));

        var (otherItems, _) = await repository.GetPageAsync(null, otherStudent.Id, 1, 10);

        Assert.Equal(
            new[] { draftOtherStudent.Id, published.Id },
            otherItems.Select(course => course.Id));

        Assert.DoesNotContain(draftNotEnrolled.Id, items.Select(course => course.Id));
        Assert.DoesNotContain(draftWithdrawn.Id, items.Select(course => course.Id));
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
