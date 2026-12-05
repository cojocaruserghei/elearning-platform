using EducationPlatform.Api.Endpoints.Courses;
using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.UseCases.Queries.GetCourseById;
using EducationPlatform.Domain.Entities;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.Courses;

public sealed class GetCourseByIdEndpointTests
{
    [Fact]
    public async Task HandleAsync_WhenCourseIsVisible_Returns200WithTheMappedCourse()
    {
        // Arrange
        var now = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        var course = Course.Create("Test Course", "Description", Guid.NewGuid(), now);
        course.Archive(now.AddMinutes(5));

        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.Is<GetCourseByIdQuery>(query => query.Id == course.Id),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(course);

        var endpoint = Factory.Create<GetCourseByIdEndpoint>(sender.Object);

        // Act
        await endpoint.HandleAsync(
            new GetCourseByIdRequest { Id = course.Id },
            CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        Assert.NotNull(endpoint.Response);
        Assert.Equal(course.Id, endpoint.Response.Id);
        Assert.Equal("Test Course", endpoint.Response.Title);
        Assert.Equal("Description", endpoint.Response.Description);
        Assert.Equal(course.TeacherId, endpoint.Response.TeacherId);
        Assert.Equal("Archived", endpoint.Response.Status);
        Assert.Equal(now, endpoint.Response.CreatedAt);
        Assert.Equal(now.AddMinutes(5), endpoint.Response.UpdatedAt);
    }

    [Fact]
    public async Task HandleAsync_WhenHandlerReturnsNull_Returns404()
    {
        // Arrange
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(It.IsAny<GetCourseByIdQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Course?)null);

        var endpoint = Factory.Create<GetCourseByIdEndpoint>(sender.Object);

        // Act
        await endpoint.HandleAsync(
            new GetCourseByIdRequest { Id = Guid.NewGuid() },
            CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status404NotFound, endpoint.HttpContext.Response.StatusCode);
    }
}
