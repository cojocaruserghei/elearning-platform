using EducationPlatform.Domain.Entities;
using EducationPlatform.Infrastructure.Identity;
using EducationPlatform.Infrastructure.Persistence;
using EducationPlatform.Infrastructure.Persistence.Repositories;

namespace EducationPlatform.IntegrationTests.LiveClassrooms;

/// <summary>004 FR-015 against PostgreSQL: chat history pages, oldest first, one classroom only.</summary>
[Collection(PostgresCollection.Name)]
public sealed class ClassroomMessageRepositoryTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task GetPageAsync_ReturnsTheClassroomsMessagesOldestFirst_WithTheTotalCount()
    {
        // Arrange
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var teacher = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = $"user-{Guid.NewGuid():N}@example.test",
            Email = $"user-{Guid.NewGuid():N}@example.test",
            DisplayName = "Ana Teacher"
        };
        context.Users.Add(teacher);
        var course = Course.Create("Algebra", null, teacher.Id, Now.AddDays(-30));
        course.Publish(Now.AddDays(-29));
        context.Courses.Add(course);
        var classroom = AddClassroom(context, course.Id);
        var otherClassroom = AddClassroom(context, course.Id);

        // Saved out of order; five messages in the classroom, one in another.
        foreach (var minute in new[] { 3, 1, 5, 2, 4 })
        {
            context.ClassroomMessages.Add(
                ClassroomMessage.Create(classroom.Id, teacher.Id, "Ana", $"Message {minute}", Now.AddMinutes(minute)));
        }

        context.ClassroomMessages.Add(ClassroomMessage.Create(otherClassroom.Id, teacher.Id, "Ana", "Elsewhere", Now));
        classroom.Close(Now.AddHours(1));
        await context.SaveChangesAsync();

        await using var read = PostgresFixture.CreateDbContext(connectionString);
        var repository = new ClassroomMessageRepository(read);

        // Act
        var (firstPage, total) = await repository.GetPageAsync(classroom.Id, 1, 2);
        var (lastPage, _) = await repository.GetPageAsync(classroom.Id, 3, 2);
        var (pastTheEnd, _) = await repository.GetPageAsync(classroom.Id, 4, 2);

        // Assert
        Assert.Equal(5, total);
        Assert.Equal(["Message 1", "Message 2"], firstPage.Select(message => message.Content));
        Assert.Equal(["Message 5"], lastPage.Select(message => message.Content));
        Assert.Empty(pastTheEnd);
    }

    [Fact]
    public async Task GetForReplayAsync_ReturnsTheFirstMessagesOldestFirst_ForOneClassroom()
    {
        // Arrange (013 research R9)
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var context = PostgresFixture.CreateDbContext(connectionString);
        var teacher = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = $"user-{Guid.NewGuid():N}@example.test",
            Email = $"user-{Guid.NewGuid():N}@example.test",
            DisplayName = "Ana Teacher"
        };
        context.Users.Add(teacher);
        var course = Course.Create("Algebra", null, teacher.Id, Now.AddDays(-30));
        course.Publish(Now.AddDays(-29));
        context.Courses.Add(course);
        var classroom = AddClassroom(context, course.Id);
        var otherClassroom = AddClassroom(context, course.Id);

        foreach (var minute in new[] { 3, 1, 5, 2, 4 })
        {
            context.ClassroomMessages.Add(
                ClassroomMessage.Create(classroom.Id, teacher.Id, "Ana", $"Message {minute}", Now.AddMinutes(minute)));
        }

        context.ClassroomMessages.Add(ClassroomMessage.Create(otherClassroom.Id, teacher.Id, "Ana", "Elsewhere", Now));
        await context.SaveChangesAsync();

        await using var read = PostgresFixture.CreateDbContext(connectionString);
        var repository = new ClassroomMessageRepository(read);

        // Act
        var all = await repository.GetForReplayAsync(classroom.Id, 10);
        var capped = await repository.GetForReplayAsync(classroom.Id, 3);

        // Assert
        Assert.Equal(["Message 1", "Message 2", "Message 3", "Message 4", "Message 5"], all.Select(message => message.Content));
        Assert.Equal(["Message 1", "Message 2", "Message 3"], capped.Select(message => message.Content));
    }

    private static LiveClassroom AddClassroom(EducationPlatformDbContext context, Guid courseId)
    {
        var session = CourseSession.Create(courseId, "Lesson", null, Now, Now.AddHours(1), Now.AddDays(-10));
        session.Start(Now);
        context.CourseSessions.Add(session);
        var classroom = LiveClassroom.Create(session.Id, Now);
        context.LiveClassrooms.Add(classroom);
        return classroom;
    }
}
