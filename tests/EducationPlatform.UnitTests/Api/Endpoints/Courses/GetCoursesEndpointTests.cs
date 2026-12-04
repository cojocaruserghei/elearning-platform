using EducationPlatform.Api.Endpoints.Courses;
using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.UseCases.Queries.GetCourses;
using EducationPlatform.Domain.Entities;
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
            .ReturnsAsync(new GetCoursesResult([draft, published], 12, 2, 10));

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
                Assert.Equal("Draft", item.Status);
                Assert.Equal(draft.CreatedAt, item.CreatedAt);
                Assert.Equal(draft.UpdatedAt, item.UpdatedAt);
            },
            item =>
            {
                Assert.Equal(published.Id, item.Id);
                Assert.Null(item.Description);
                Assert.Equal("Published", item.Status);
                Assert.Equal(published.UpdatedAt, item.UpdatedAt);
            });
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
