using EducationPlatform.Api.Endpoints.CourseSessions;
using EducationPlatform.Api.Endpoints.CourseSessions.DTO;
using EducationPlatform.Application.CourseSessions.UseCases.Queries.GetLiveCourseSessions;
using EducationPlatform.UnitTests.Application.CourseSessions;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.CourseSessions;

public sealed class GetLiveCourseSessionsEndpointTests
{
    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task Handle_Success_Returns200WithTheContractFields()
    {
        // Arrange
        var live = GetLiveCourseSessionsQueryHandlerTests.CreateLiveSession();
        sender
            .Setup(x => x.Send(
                It.Is<GetLiveCourseSessionsQuery>(query => query.Page == 1 && query.PageSize == 20),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetLiveCourseSessionsResult.Success([live], 1, 1, 20));
        var endpoint = Factory.Create<GetLiveCourseSessionsEndpoint>(sender.Object);

        // Act
        await endpoint.HandleAsync(new GetLiveCourseSessionsRequest(), CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        var response = endpoint.Response;
        Assert.Equal(1, response.Page);
        Assert.Equal(20, response.PageSize);
        Assert.Equal(1, response.TotalCount);
        Assert.Equal(1, response.TotalPages);

        var item = Assert.Single(response.Items);
        Assert.Equal(live.SessionId, item.SessionId);
        Assert.Equal(live.CourseId, item.CourseId);
        Assert.Equal("Algebra I", item.CourseTitle);
        Assert.Equal("Week 3", item.SessionTitle);
        Assert.Equal(live.TeacherId, item.TeacherId);
        Assert.Equal("Ana Popescu", item.TeacherDisplayName);
        Assert.Equal(live.ScheduledStartsAt, item.ScheduledStartsAt);
        Assert.Equal(live.ScheduledEndsAt, item.ScheduledEndsAt);
        Assert.Equal(live.StartedAt, item.StartedAt);
        Assert.Equal(live.LiveClassroomId, item.LiveClassroomId);
    }

    [Fact]
    public async Task Handle_Forbidden_Returns403()
    {
        // Arrange
        sender
            .Setup(x => x.Send(It.IsAny<GetLiveCourseSessionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetLiveCourseSessionsResult.Failure(GetLiveCourseSessionsError.Forbidden));
        var endpoint = Factory.Create<GetLiveCourseSessionsEndpoint>(sender.Object);

        // Act
        await endpoint.HandleAsync(new GetLiveCourseSessionsRequest(), CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status403Forbidden, endpoint.HttpContext.Response.StatusCode);
    }
}
