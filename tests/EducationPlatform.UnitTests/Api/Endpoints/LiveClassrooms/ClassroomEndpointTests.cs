using System.Text.Json;
using EducationPlatform.Api.Endpoints.LiveClassrooms;
using EducationPlatform.Api.Endpoints.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.JoinLiveClassroom;
using EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetClassroomChatHistory;
using EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetLiveClassroom;
using EducationPlatform.Domain.Entities;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.UnitTests.Api.Endpoints.LiveClassrooms;

public sealed class ClassroomEndpointTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly Mock<ISender> sender = new();
    private readonly Guid classroomId = Guid.NewGuid();

    [Fact]
    public async Task Join_Success_Returns200WithTheTokenAndPermissions()
    {
        var participantId = Guid.NewGuid();
        sender
            .Setup(s => s.Send(new JoinLiveClassroomCommand(classroomId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(JoinLiveClassroomResult.Success(new ClassroomJoin(
                new ClassroomConnectionToken("wss://livekit.test", "jwt", Now.AddHours(1)),
                participantId,
                "Sam",
                IsModerator: false,
                CanPublishMedia: true)));
        var endpoint = CreateEndpoint<JoinLiveClassroomEndpoint>();

        await endpoint.HandleAsync(new ClassroomRequest { ClassroomId = classroomId }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        var response = await ReadAsync<JoinLiveClassroomResponse>(endpoint.HttpContext);
        Assert.Equal("wss://livekit.test", response.ServerUrl);
        Assert.Equal("jwt", response.AccessToken);
        Assert.Equal(participantId, response.ParticipantId);
        Assert.Equal("Sam", response.DisplayName);
        Assert.False(response.IsModerator);
        Assert.True(response.CanPublishMedia);
    }

    [Theory]
    [InlineData(JoinLiveClassroomError.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(JoinLiveClassroomError.ParticipantRemoved, StatusCodes.Status403Forbidden)]
    [InlineData(JoinLiveClassroomError.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(JoinLiveClassroomError.ClassroomClosed, StatusCodes.Status409Conflict)]
    public async Task Join_Failure_ReturnsProblemDetails(JoinLiveClassroomError error, int status)
    {
        sender
            .Setup(s => s.Send(It.IsAny<JoinLiveClassroomCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(JoinLiveClassroomResult.Failure(error));
        var endpoint = CreateEndpoint<JoinLiveClassroomEndpoint>();

        await endpoint.HandleAsync(new ClassroomRequest { ClassroomId = classroomId }, CancellationToken.None);

        await AssertProblemAsync(endpoint.HttpContext, status);
    }

    [Fact]
    public async Task Get_Success_Returns200WithTheClassroom()
    {
        var session = CourseSession.Create(Guid.NewGuid(), "Lesson 1", null, Now, Now.AddHours(1), Now.AddDays(-1));
        var classroom = LiveClassroom.Create(session.Id, Now);
        sender
            .Setup(s => s.Send(new GetLiveClassroomQuery(classroom.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetLiveClassroomResult.Success(classroom, session, "Algebra", isModerator: true, isCourseTeacher: true));
        var endpoint = CreateEndpoint<GetLiveClassroomEndpoint>();

        await endpoint.HandleAsync(new ClassroomRequest { ClassroomId = classroom.Id }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        var response = await ReadAsync<GetLiveClassroomResponse>(endpoint.HttpContext);
        Assert.Equal(classroom.Id, response.Id);
        Assert.Equal("Algebra", response.CourseTitle);
        Assert.Equal("Lesson 1", response.SessionTitle);
        Assert.Equal("Open", response.ClassroomStatus);
        Assert.Equal(session.CourseId, response.CourseId);
        Assert.True(response.IsModerator);
        Assert.True(response.IsCourseTeacher);
    }

    [Theory]
    [InlineData(GetLiveClassroomError.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(GetLiveClassroomError.NotFound, StatusCodes.Status404NotFound)]
    public async Task Get_Failure_ReturnsProblemDetails(GetLiveClassroomError error, int status)
    {
        sender
            .Setup(s => s.Send(It.IsAny<GetLiveClassroomQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetLiveClassroomResult.Failure(error));
        var endpoint = CreateEndpoint<GetLiveClassroomEndpoint>();

        await endpoint.HandleAsync(new ClassroomRequest { ClassroomId = classroomId }, CancellationToken.None);

        await AssertProblemAsync(endpoint.HttpContext, status);
    }

    [Fact]
    public async Task ChatHistory_Success_Returns200WithThePage()
    {
        var message = new ClassroomChatMessage(Guid.NewGuid(), Guid.NewGuid(), "Sam", "Hi", Now);
        sender
            .Setup(s => s.Send(
                new GetClassroomChatHistoryQuery(classroomId, 2, 10, message.Id),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetClassroomChatHistoryResult.Success([message], 11, 2, 10));
        var endpoint = CreateEndpoint<GetClassroomChatHistoryEndpoint>();

        await endpoint.HandleAsync(
            new GetClassroomChatHistoryRequest
            {
                ClassroomId = classroomId,
                PageNumber = 2,
                PageSize = 10,
                MessageId = message.Id
            },
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        var response = await ReadAsync<GetClassroomChatHistoryResponse>(endpoint.HttpContext);
        Assert.Equal("Hi", Assert.Single(response.Items).Content);
        Assert.Equal(11, response.TotalCount);
        Assert.Equal(2, response.TotalPages);
    }

    [Theory]
    [InlineData(GetClassroomChatHistoryError.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(GetClassroomChatHistoryError.NotFound, StatusCodes.Status404NotFound)]
    public async Task ChatHistory_Failure_ReturnsProblemDetails(GetClassroomChatHistoryError error, int status)
    {
        sender
            .Setup(s => s.Send(It.IsAny<GetClassroomChatHistoryQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetClassroomChatHistoryResult.Failure(error));
        var endpoint = CreateEndpoint<GetClassroomChatHistoryEndpoint>();

        await endpoint.HandleAsync(new GetClassroomChatHistoryRequest { ClassroomId = classroomId }, CancellationToken.None);

        await AssertProblemAsync(endpoint.HttpContext, status);
    }

    private TEndpoint CreateEndpoint<TEndpoint>()
        where TEndpoint : class, IEndpoint
    {
        var endpoint = Factory.Create<TEndpoint>(sender.Object);
        endpoint.HttpContext.Response.Body = new MemoryStream();
        return endpoint;
    }

    private static async Task<T> ReadAsync<T>(HttpContext httpContext)
    {
        httpContext.Response.Body.Position = 0;
        return (await JsonSerializer.DeserializeAsync<T>(httpContext.Response.Body, Json))!;
    }

    private static async Task AssertProblemAsync(HttpContext httpContext, int status)
    {
        Assert.Equal(status, httpContext.Response.StatusCode);
        var problem = await ReadAsync<ProblemDetails>(httpContext);
        Assert.Equal(status, problem.Status);
        Assert.False(string.IsNullOrWhiteSpace(problem.Title));
        Assert.False(string.IsNullOrWhiteSpace(problem.Detail));
    }
}
