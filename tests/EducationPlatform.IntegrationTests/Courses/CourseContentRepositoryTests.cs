using EducationPlatform.Domain.Entities;
using EducationPlatform.Infrastructure.Persistence.Repositories;

namespace EducationPlatform.IntegrationTests.Courses;

/// <summary>001 FR-014a with 012 FR-009: materials and FAQ entries are course content.</summary>
[Collection(PostgresCollection.Name)]
public sealed class CourseContentRepositoryTests(PostgresFixture fixture)
{
    [Fact]
    public async Task HasContent_OnlyAMaterial_IsTrue()
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());
        var teacher = ContentData.AddUser(context);
        var course = ContentData.AddCourse(context, teacher.Id);
        var empty = ContentData.AddCourse(context, teacher.Id);
        ContentData.AddMaterial(context, course.Id, teacher.Id);
        await context.SaveChangesAsync();

        var repository = new CourseRepository(context);

        Assert.True(await repository.HasContentAsync(course.Id));
        Assert.False(await repository.HasContentAsync(empty.Id));
    }

    [Fact]
    public async Task HasContent_OnlyAnFaqEntry_IsTrue()
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());
        var teacher = ContentData.AddUser(context);
        var course = ContentData.AddCourse(context, teacher.Id);
        context.CourseFaqItems.Add(CourseFaqItem.Create(Guid.NewGuid(), course.Id, "Q?", "A.", 0, ContentData.Now));
        await context.SaveChangesAsync();

        Assert.True(await new CourseRepository(context).HasContentAsync(course.Id));
    }
}
