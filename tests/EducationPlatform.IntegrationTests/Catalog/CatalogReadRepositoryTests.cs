using EducationPlatform.Application.Catalog.Models;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Persistence.Repositories;
using static EducationPlatform.IntegrationTests.Catalog.CatalogData;

namespace EducationPlatform.IntegrationTests.Catalog;

/// <summary>
/// 006 FR-001 to FR-006 against PostgreSQL: the Published-only filter, the next-session rule, the sort
/// order with undated courses last, paging, and the public schedule. 020: search by title or teacher, and
/// the Newest and Oldest orders.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class CatalogReadRepositoryTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task GetPage_ListsOnlyPublishedCourses_SoonestFirst_UndatedLast()
    {
        var connectionString = await fixture.CreateDatabaseAsync();

        try
        {
            await using var context = PostgresFixture.CreateDbContext(connectionString);
            var teacher = AddTeacher(context, "Maria Popescu");

            var inNineDays = AddCourse(context, teacher.Id, "A course", CourseStatus.Published, Now, "## A **bold** start");
            var tomorrow = AddCourse(context, teacher.Id, "B course", CourseStatus.Published, Now);
            var undatedZ = AddCourse(context, teacher.Id, "Z undated", CourseStatus.Published, Now);
            var undatedC = AddCourse(context, teacher.Id, "C undated", CourseStatus.Published, Now);
            var draft = AddCourse(context, teacher.Id, "Draft", CourseStatus.Draft, Now);
            var archived = AddCourse(context, teacher.Id, "Archived", CourseStatus.Archived, Now);

            AddSession(context, inNineDays.Id, "Later", Now.AddDays(9));
            AddSession(context, inNineDays.Id, "Sooner", Now.AddDays(2));
            AddSession(context, inNineDays.Id, "Cancelled", Now.AddDays(1), CourseSessionStatus.Cancelled);
            AddSession(context, tomorrow.Id, "Tomorrow", Now.AddDays(1));
            AddSession(context, tomorrow.Id, "Done", Now.AddDays(-7), CourseSessionStatus.Completed);

            // Only Live, past or cancelled sessions: the course counts as undated (FR-003).
            AddSession(context, undatedC.Id, "Live now", Now.AddMinutes(-10), CourseSessionStatus.Live);
            AddSession(context, undatedC.Id, "Missed start", Now.AddMinutes(-30));

            AddSession(context, draft.Id, "Draft session", Now.AddHours(1));
            await context.SaveChangesAsync();

            var repository = new CatalogReadRepository(context);
            var (items, totalCount) = await repository.GetPageAsync(Now, CatalogListFilter.None, 1, 20);

            Assert.Equal(4, totalCount);
            Assert.Equal(
                [tomorrow.Id, inNineDays.Id, undatedC.Id, undatedZ.Id],
                items.Select(item => item.Id));
            Assert.DoesNotContain(items, item => item.Id == draft.Id || item.Id == archived.Id);

            var first = items[0];
            Assert.Equal("B course", first.Title);
            Assert.Equal("Maria Popescu", first.TeacherDisplayName);
            Assert.Equal(Now.AddDays(1), first.NextSessionStartsAt);
            Assert.Equal(1, first.UpcomingSessionCount);

            var second = items[1];
            Assert.Equal(Now.AddDays(2), second.NextSessionStartsAt);
            Assert.Equal(2, second.UpcomingSessionCount);
            Assert.Equal("## A **bold** start", second.Description);

            Assert.All(items.Skip(2), item =>
            {
                Assert.Null(item.NextSessionStartsAt);
                Assert.Equal(0, item.UpcomingSessionCount);
            });
        }
        finally
        {
            ClearPool(connectionString);
        }
    }

    [Fact]
    public async Task GetPage_PagesAreStableAndCountTheWholeCatalog()
    {
        var connectionString = await fixture.CreateDatabaseAsync();

        try
        {
            await using var context = PostgresFixture.CreateDbContext(connectionString);
            var teacher = AddTeacher(context);

            for (var index = 0; index < 5; index++)
            {
                // Same title and no sessions: only the ID tie-break orders them.
                AddCourse(context, teacher.Id, "Same title", CourseStatus.Published, Now);
            }

            await context.SaveChangesAsync();

            var repository = new CatalogReadRepository(context);
            var (all, total) = await repository.GetPageAsync(Now, CatalogListFilter.None, 1, 5);

            var paged = new List<Guid>();
            for (var page = 1; page <= 3; page++)
            {
                var (items, pageTotal) = await repository.GetPageAsync(Now, CatalogListFilter.None, page, 2);
                Assert.Equal(5, pageTotal);
                paged.AddRange(items.Select(item => item.Id));
            }

            Assert.Equal(5, total);
            Assert.Equal(all.Select(item => item.Id), paged);
        }
        finally
        {
            ClearPool(connectionString);
        }
    }

    [Fact]
    public async Task GetPage_Search_MatchesPublishedTitleOrTeacher_IgnoringCaseAndAccents()
    {
        var connectionString = await fixture.CreateDatabaseAsync();

        try
        {
            await using var context = PostgresFixture.CreateDbContext(connectionString);
            var stefan = AddTeacher(context, "Ștefan Popescu");
            var maria = AddTeacher(context, "Maria Ionescu");

            var geometry = AddCourse(context, stefan.Id, "Geometry", CourseStatus.Published, Now);
            var health = AddCourse(context, maria.Id, "Sănătate publică", CourseStatus.Published, Now);
            AddCourse(context, stefan.Id, "Stefan's draft", CourseStatus.Draft, Now);
            AddCourse(context, maria.Id, "Sanatate archive", CourseStatus.Archived, Now);
            await context.SaveChangesAsync();

            var repository = new CatalogReadRepository(context);

            async Task<Guid[]> Search(string search)
            {
                var (items, total) = await repository.GetPageAsync(Now, new CatalogListFilter(search), 1, 20);

                Assert.Equal(items.Count, total);
                return [.. items.Select(item => item.Id)];
            }

            // Teacher name, accents and case ignored; Draft and Archived never match.
            Assert.Equal([geometry.Id], await Search("STEFAN"));
            Assert.Equal([health.Id], await Search("sanatate"));
            Assert.Equal([health.Id], await Search("ionescu"));
            Assert.Empty(await Search("example.test"));
            Assert.Empty(await Search("draft"));
        }
        finally
        {
            ClearPool(connectionString);
        }
    }

    [Fact]
    public async Task GetPage_NewestAndOldest_OrderByCreationDateWithStableTies()
    {
        var connectionString = await fixture.CreateDatabaseAsync();

        try
        {
            await using var context = PostgresFixture.CreateDbContext(connectionString);
            var teacher = AddTeacher(context);

            var old = AddCourse(context, teacher.Id, "Old", CourseStatus.Published, Now, createdAt: Now.AddDays(-60));
            var recent = AddCourse(context, teacher.Id, "Recent", CourseStatus.Published, Now, createdAt: Now.AddDays(-30));
            var tiedA = AddCourse(context, teacher.Id, "Tied A", CourseStatus.Published, Now, createdAt: Now.AddDays(-45));
            var tiedB = AddCourse(context, teacher.Id, "Tied B", CourseStatus.Published, Now, createdAt: Now.AddDays(-45));

            // The default order puts this one first, by its session.
            AddSession(context, old.Id, "Soon", Now.AddDays(1));
            await context.SaveChangesAsync();

            var repository = new CatalogReadRepository(context);

            var (next, _) = await repository.GetPageAsync(Now, CatalogListFilter.None, 1, 20);
            Assert.Equal(old.Id, next[0].Id);

            async Task<List<Guid>> PageByPage(CatalogSort sort)
            {
                var ids = new List<Guid>();

                for (var page = 1; page <= 4; page++)
                {
                    var (items, total) = await repository.GetPageAsync(Now, new CatalogListFilter(null, sort), page, 1);
                    Assert.Equal(4, total);
                    ids.Add(Assert.Single(items).Id);
                }

                return ids;
            }

            var newest = await PageByPage(CatalogSort.Newest);
            var oldest = await PageByPage(CatalogSort.Oldest);

            Assert.Equal(recent.Id, newest[0]);
            Assert.Equal(old.Id, newest[3]);
            Assert.Equal(new[] { tiedA.Id, tiedB.Id }.Order(), newest.Skip(1).Take(2).Order());

            Assert.Equal(old.Id, oldest[0]);
            Assert.Equal(recent.Id, oldest[3]);

            // The Id tiebreaker is ascending in both orders, so the tied pair keeps its relative order.
            Assert.Equal(newest.Skip(1).Take(2), oldest.Skip(1).Take(2));

            var (searched, searchedTotal) = await repository.GetPageAsync(
                Now, new CatalogListFilter("tied", CatalogSort.Oldest), 1, 20);
            Assert.Equal(2, searchedTotal);
            Assert.Equal(oldest.Skip(1).Take(2), searched.Select(item => item.Id));
        }
        finally
        {
            ClearPool(connectionString);
        }
    }

    [Fact]
    public async Task GetPublishedCourse_ReturnsDescriptionAndOnlyScheduledAndLiveSessionsInOrder()
    {
        var connectionString = await fixture.CreateDatabaseAsync();

        try
        {
            await using var context = PostgresFixture.CreateDbContext(connectionString);
            var teacher = AddTeacher(context, "Ion Rusu");
            var course = AddCourse(context, teacher.Id, "Algebra", CourseStatus.Published, Now, "## Full\n\n*Markdown*");

            var later = AddSession(context, course.Id, "Week 3", Now.AddDays(14), description: "private notes");
            var next = AddSession(context, course.Id, "Week 2", Now.AddDays(7));
            var live = AddSession(context, course.Id, "Week 1", Now.AddMinutes(-15), CourseSessionStatus.Live);
            var missed = AddSession(context, course.Id, "Not started", Now.AddMinutes(-40));
            AddSession(context, course.Id, "Done", Now.AddDays(-7), CourseSessionStatus.Completed);
            AddSession(context, course.Id, "Cancelled", Now.AddDays(3), CourseSessionStatus.Cancelled);
            await context.SaveChangesAsync();

            var details = await new CatalogReadRepository(context).GetPublishedCourseAsync(course.Id, Now);

            Assert.NotNull(details);
            Assert.Equal("Algebra", details.Title);
            Assert.Equal("## Full\n\n*Markdown*", details.Description);
            Assert.Equal("Ion Rusu", details.TeacherDisplayName);

            // A Live session is in the schedule but is never the next session (FR-003, FR-005).
            Assert.Equal(next.StartsAt, details.NextSessionStartsAt);
            Assert.Equal(
                [missed.Id, live.Id, next.Id, later.Id],
                details.Sessions.Select(session => session.Id));
            Assert.Equal(CourseSessionStatus.Live, details.Sessions[1].Status);
            Assert.Equal(later.EndsAt, details.Sessions[3].EndsAt);
        }
        finally
        {
            ClearPool(connectionString);
        }
    }

    [Theory]
    [InlineData(CourseStatus.Draft)]
    [InlineData(CourseStatus.Archived)]
    public async Task GetPublishedCourse_NotPublished_ReturnsNull(CourseStatus status)
    {
        var connectionString = await fixture.CreateDatabaseAsync();

        try
        {
            await using var context = PostgresFixture.CreateDbContext(connectionString);
            var teacher = AddTeacher(context);
            var course = AddCourse(context, teacher.Id, "Hidden", status, Now);
            await context.SaveChangesAsync();

            var repository = new CatalogReadRepository(context);

            Assert.Null(await repository.GetPublishedCourseAsync(course.Id, Now));
            Assert.Null(await repository.GetPublishedCourseAsync(Guid.NewGuid(), Now));
        }
        finally
        {
            ClearPool(connectionString);
        }
    }
}
