using EducationPlatform.Application.Common.Behaviors;
using EducationPlatform.Application.Courses.UseCases.Queries.GetCourses;
using FluentValidation;
using MediatR;

namespace EducationPlatform.UnitTests.Application.Common.Behaviors;

public class ValidationBehaviorTests
{
    [Fact]
    public async Task Handle_WhenValidationFails_ShouldThrowAndNotCallNext()
    {
        // Arrange
        var behavior = new ValidationBehavior<GetCoursesQuery, string>(
            [new GetCoursesQueryValidator()]);

        var nextCalled = false;

        RequestHandlerDelegate<string> next = _ =>
        {
            nextCalled = true;
            return Task.FromResult("Handler executed");
        };

        var query = new GetCoursesQuery(PageNumber: 0, PageSize: 10);

        // Act & Assert
        await Assert.ThrowsAsync<ValidationException>(() =>
            behavior.Handle(query, next, CancellationToken.None));

        Assert.False(nextCalled);
    }

    [Fact]
    public async Task Handle_WhenValidationPasses_ShouldCallNext()
    {
        // Arrange
        var behavior = new ValidationBehavior<GetCoursesQuery, string>(
            [new GetCoursesQueryValidator()]);

        var nextCalled = false;

        RequestHandlerDelegate<string> next = _ =>
        {
            nextCalled = true;
            return Task.FromResult("Handler executed");
        };

        var query = new GetCoursesQuery(PageNumber: 1, PageSize: 10);

        // Act
        var result = await behavior.Handle(
            query, next, CancellationToken.None);

        // Assert
        Assert.True(nextCalled);
        Assert.Equal("Handler executed", result);
    }
}
