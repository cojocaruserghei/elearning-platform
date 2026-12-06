using System.Text.Json;
using EducationPlatform.Api.Endpoints.LiveClassrooms;
using EducationPlatform.Api.Endpoints.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.WatchLiveClassroom;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.UnitTests.Api.Endpoints.LiveClassrooms;

// 016 contracts/classroom-watch-api.md.
public sealed class WatchLiveClassroomEndpointTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 9, 0, 0, TimeSpan.Zero);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly Mock<ISender> sender = new();
    private readonly Guid classroomId = Guid.NewGuid();

    [Fact]
    public async Task Watch_Success_Returns200WithThePassAndSessionDetails()
    {
        var courseId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        sender
            .Setup(s => s.Send(new WatchLiveClassroomCommand(classroomId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(WatchLiveClassroomResult.Success(new ClassroomWatch(
                new ClassroomConnectionToken("wss://livekit.test", "jwt", Now.AddHours(1)),
                classroomId,
                courseId,
                sessionId,
                "Algebra I",
                "Week 3",
                Now.AddMinutes(-8))));
        var endpoint = CreateEndpoint();

        await endpoint.HandleAsync(new ClassroomRequest { ClassroomId = classroomId }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        var response = await ReadAsync<WatchLiveClassroomResponse>(endpoint.HttpContext);
        Assert.Equal("wss://livekit.test", response.ServerUrl);
        Assert.Equal("jwt", response.AccessToken);
        Assert.Equal(Now.AddHours(1), response.ExpiresAt);
        Assert.Equal(classroomId, response.ClassroomId);
        Assert.Equal(courseId, response.CourseId);
        Assert.Equal(sessionId, response.SessionId);
        Assert.Equal("Algebra I", response.CourseTitle);
        Assert.Equal("Week 3", response.SessionTitle);
        Assert.Equal(Now.AddMinutes(-8), response.StartedAt);
    }

    [Theory]
    [InlineData(WatchLiveClassroomError.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(WatchLiveClassroomError.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(WatchLiveClassroomError.ClassroomClosed, StatusCodes.Status409Conflict)]
    public async Task Watch_Failure_ReturnsProblemDetails(WatchLiveClassroomError error, int status)
    {
        sender
            .Setup(s => s.Send(It.IsAny<WatchLiveClassroomCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(WatchLiveClassroomResult.Failure(error));
        var endpoint = CreateEndpoint();

        await endpoint.HandleAsync(new ClassroomRequest { ClassroomId = classroomId }, CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
        var problem = await ReadAsync<ProblemDetails>(endpoint.HttpContext);
        Assert.Equal(status, problem.Status);
        Assert.False(string.IsNullOrWhiteSpace(problem.Detail));

        if (error == WatchLiveClassroomError.ClassroomClosed)
        {
            Assert.Equal("Classroom is closed.", problem.Title);
        }
    }

    private WatchLiveClassroomEndpoint CreateEndpoint()
    {
        var endpoint = Factory.Create<WatchLiveClassroomEndpoint>(sender.Object);
        endpoint.HttpContext.Response.Body = new MemoryStream();
        return endpoint;
    }

    private static async Task<T> ReadAsync<T>(HttpContext httpContext)
    {
        httpContext.Response.Body.Position = 0;
        return (await JsonSerializer.DeserializeAsync<T>(httpContext.Response.Body, Json))!;
    }
}
