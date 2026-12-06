using EducationPlatform.Api.Endpoints.Courses;
using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.Models;
using EducationPlatform.Application.Courses.UseCases.Queries.GetCourses;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.Courses;

public sealed class GetCoursesEndpointTests
{
    [Fact]
    public async Task HandleAsync_ReturnsMappedItemsAndPagingFields()
    {
        // Arrange
        var now = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

        var draft = Course.Create("Draft course", "Notes", Guid.NewGuid(), now);
        var published = Course.Create("Published course", null, Guid.NewGuid(), now.AddMinutes(-5));
        published.Publish(now.AddMinutes(1));

        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.Is<GetCoursesQuery>(query => query.PageNumber == 2 && query.PageSize == 10),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetCoursesResult(
                [new CourseListItem(draft, "Ana Popescu"), new CourseListItem(published, null)], 12, 2, 10));

        var endpoint = Factory.Create<GetCoursesEndpoint>(sender.Object);

        // Act
        await endpoint.HandleAsync(
            new GetCoursesRequest { PageNumber = 2, PageSize = 10 },
            CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);

        var response = endpoint.Response;
        Assert.NotNull(response);
        Assert.Equal(12, response.TotalCount);
        Assert.Equal(2, response.PageNumber);
        Assert.Equal(10, response.PageSize);
        Assert.Equal(2, response.TotalPages);

        Assert.Collection(
            response.Items,
            item =>
            {
                Assert.Equal(draft.Id, item.Id);
                Assert.Equal("Draft course", item.Title);
                Assert.Equal("Notes", item.Description);
                Assert.Equal(draft.TeacherId, item.TeacherId);
                Assert.Equal("Ana Popescu", item.TeacherDisplayName);
                Assert.Equal("Draft", item.Status);
                Assert.Equal(draft.CreatedAt, item.CreatedAt);
                Assert.Equal(draft.UpdatedAt, item.UpdatedAt);
            },
            item =>
            {
                Assert.Equal(published.Id, item.Id);
                Assert.Null(item.Description);
                Assert.Null(item.TeacherDisplayName);
                Assert.Equal("Published", item.Status);
                Assert.Equal(published.UpdatedAt, item.UpdatedAt);
            });
    }

    [Theory]
    [InlineData("Draft", CourseStatus.Draft)]
    [InlineData("published", CourseStatus.Published)]
    [InlineData("ARCHIVED", CourseStatus.Archived)]
    public async Task HandleAsync_SendsTheFilters(string status, CourseStatus expected)
    {
        // Arrange
        var teacherId = Guid.NewGuid();
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(It.IsAny<GetCoursesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetCoursesResult([], 0, 1, 10));

        var endpoint = Factory.Create<GetCoursesEndpoint>(sender.Object);

        // Act
        await endpoint.HandleAsync(
            new GetCoursesRequest { Search = "alg", Status = status, TeacherId = teacherId },
            CancellationToken.None);

        // Assert
        sender.Verify(x => x.Send(
            It.Is<GetCoursesQuery>(query =>
                query.Search == "alg" &&
                query.Status == expected &&
                query.TeacherId == teacherId),
            It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task HandleAsync_WithoutStatus_SendsNoStatus()
    {
        // Arrange
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(It.IsAny<GetCoursesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetCoursesResult([], 0, 1, 10));

        var endpoint = Factory.Create<GetCoursesEndpoint>(sender.Object);

        // Act
        await endpoint.HandleAsync(new GetCoursesRequest { Status = " " }, CancellationToken.None);

        // Assert
        sender.Verify(x => x.Send(
            It.Is<GetCoursesQuery>(query => query.Status == null && query.Search == null && query.TeacherId == null),
            It.IsAny<CancellationToken>()));
    }

    [Theory]
    [InlineData("Bogus")]
    [InlineData("1")]
    public async Task HandleAsync_UnknownStatus_Returns400WithoutSending(string status)
    {
        // Arrange
        var sender = new Mock<ISender>();
        var endpoint = Factory.Create<GetCoursesEndpoint>(sender.Object);
        endpoint.HttpContext.Response.Body = new MemoryStream();

        // Act
        await endpoint.HandleAsync(new GetCoursesRequest { Status = status }, CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status400BadRequest, endpoint.HttpContext.Response.StatusCode);
        sender.Verify(
            x => x.Send(It.IsAny<GetCoursesQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task HandleAsync_WhenNothingIsVisible_ReturnsEmptyPage()
    {
        // Arrange
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(It.IsAny<GetCoursesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetCoursesResult([], 0, 1, 10));

        var endpoint = Factory.Create<GetCoursesEndpoint>(sender.Object);

        // Act
        await endpoint.HandleAsync(new GetCoursesRequest(), CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        Assert.NotNull(endpoint.Response);
        Assert.Empty(endpoint.Response.Items);
        Assert.Equal(0, endpoint.Response.TotalPages);
    }
}
