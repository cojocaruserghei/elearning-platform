using EducationPlatform.Domain.Entities;
using EducationPlatform.Infrastructure.Persistence.Repositories;

namespace EducationPlatform.IntegrationTests.Courses;

/// <summary>Spec 012 data-model.md: FAQ order, count and the next position.</summary>
[Collection(PostgresCollection.Name)]
public sealed class CourseFaqRepositoryTests(PostgresFixture fixture)
{
    [Fact]
    public async Task List_OrdersBySortOrderThenCreatedAt_ForOneCourse()
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());
        var teacher = ContentData.AddUser(context);
        var course = ContentData.AddCourse(context, teacher.Id);
        var other = ContentData.AddCourse(context, teacher.Id);
        var second = Add(context, course.Id, 1, ContentData.Now);
        var firstLater = Add(context, course.Id, 0, ContentData.Now.AddMinutes(1));
        var firstEarlier = Add(context, course.Id, 0, ContentData.Now);
        Add(context, other.Id, 0, ContentData.Now);
        await context.SaveChangesAsync();

        var repository = new CourseFaqRepository(context);
        var items = await repository.ListAsync(course.Id);

        Assert.Equal([firstEarlier.Id, firstLater.Id, second.Id], items.Select(item => item.Id));
        Assert.Equal(3, await repository.CountAsync(course.Id));
        Assert.Equal(1, await repository.GetMaxSortOrderAsync(course.Id));
        Assert.Null(await repository.GetByIdAsync(other.Id, second.Id));
    }

    [Fact]
    public async Task MaxSortOrder_EmptyCourse_IsMinusOne()
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());
        var teacher = ContentData.AddUser(context);
        var course = ContentData.AddCourse(context, teacher.Id);
        await context.SaveChangesAsync();

        var repository = new CourseFaqRepository(context);

        Assert.Equal(-1, await repository.GetMaxSortOrderAsync(course.Id));
        Assert.Equal(0, await repository.CountAsync(course.Id));
    }

    private static CourseFaqItem Add(
        Infrastructure.Persistence.EducationPlatformDbContext context,
        Guid courseId,
        int sortOrder,
        DateTimeOffset createdAt)
    {
        var item = CourseFaqItem.Create(Guid.NewGuid(), courseId, "Question?", "Answer.", sortOrder, createdAt);
        context.CourseFaqItems.Add(item);
        return item;
    }
}
