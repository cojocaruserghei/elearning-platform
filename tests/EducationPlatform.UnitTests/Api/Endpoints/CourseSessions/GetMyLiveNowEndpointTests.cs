using EducationPlatform.Api.Endpoints.CourseSessions;
using EducationPlatform.Application.CourseSessions.UseCases.Queries.GetMyLiveNow;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.CourseSessions;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.CourseSessions;

/// <summary>018 contracts/live-now-api.md.</summary>
public sealed class GetMyLiveNowEndpointTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 10, 0, 0, TimeSpan.Zero);

    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task Handle_Success_Returns200WithLiveAndUpcomingItems()
    {
        var live = GetMyLiveNowQueryHandlerTests.CreateSession(CourseSessionStatus.Live, isTeaching: true);
        var upcoming = GetMyLiveNowQueryHandlerTests.CreateSession(CourseSessionStatus.Scheduled, isTeaching: false);
        sender
            .Setup(x => x.Send(It.IsAny<GetMyLiveNowQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetMyLiveNowResult.Success(Now, [live], [upcoming]));
        var endpoint = Factory.Create<GetMyLiveNowEndpoint>(sender.Object);

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        var response = endpoint.Response;
        Assert.Equal(Now, response.ServerNow);

        var liveItem = Assert.Single(response.Live);
        Assert.Equal(live.SessionId, liveItem.SessionId);
        Assert.Equal(live.CourseId, liveItem.CourseId);
        Assert.Equal("Algebra I", liveItem.CourseTitle);
        Assert.Equal("Week 3", liveItem.SessionTitle);
        Assert.Equal(live.StartsAt, liveItem.StartsAt);
        Assert.Equal(live.EndsAt, liveItem.EndsAt);
        Assert.Equal(live.StartedAt, liveItem.StartedAt);
        Assert.Equal(live.LiveClassroomId, liveItem.LiveClassroomId);
        Assert.True(liveItem.IsTeaching);

        var upcomingItem = Assert.Single(response.Upcoming);
        Assert.Equal(upcoming.SessionId, upcomingItem.SessionId);
        Assert.Equal(upcoming.StartsAt, upcomingItem.StartsAt);
        Assert.Equal(upcoming.EndsAt, upcomingItem.EndsAt);
        Assert.Equal(upcoming.StartsAt - CourseSession.StartWindowLead, upcomingItem.StartWindowOpensAt);
        Assert.Equal(upcoming.StartsAt.AddMinutes(-15), upcomingItem.StartWindowOpensAt);
        Assert.False(upcomingItem.IsTeaching);
    }

    [Fact]
    public async Task Handle_Forbidden_Returns403()
    {
        sender
            .Setup(x => x.Send(It.IsAny<GetMyLiveNowQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetMyLiveNowResult.Failure(GetMyLiveNowError.Forbidden));
        var endpoint = Factory.Create<GetMyLiveNowEndpoint>(sender.Object);

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status403Forbidden, endpoint.HttpContext.Response.StatusCode);
    }
}
