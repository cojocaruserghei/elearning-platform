using System.Text.Json;
using EducationPlatform.Api.Endpoints.CourseSessions;
using EducationPlatform.Api.Endpoints.CourseSessions.DTO;
using EducationPlatform.Application.CourseSessions.DTO;
using EducationPlatform.Application.CourseSessions.UseCases.Queries.GetMyCourseSessions;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.CourseSessions;

public sealed class GetMyCourseSessionsEndpointTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task Handle_Success_Returns200WithTeacherAndClassroom()
    {
        // Arrange
        var session = CourseSession.Create(Guid.NewGuid(), "Lesson 1", "Intro", Now, Now.AddHours(1), Now.AddDays(-1));
        session.Start(Now);
        var classroomId = Guid.NewGuid();
        sender
            .Setup(x => x.Send(It.IsAny<GetMyCourseSessionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetMyCourseSessionsResult.Success(
            [
                new MyCourseSession(new CourseSessionWithCourse(session, "Algebra", Guid.NewGuid(), "Ana Teacher", classroomId), true)
            ]));
        var endpoint = Factory.Create<GetMyCourseSessionsEndpoint>(sender.Object);
        endpoint.HttpContext.Response.Body = new MemoryStream();
        var request = new GetMyCourseSessionsRequest
        {
            From = Now,
            To = Now.AddDays(7),
            Status = ["Scheduled", "live"]
        };

        // Act
        await endpoint.HandleAsync(request, CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        sender.Verify(x => x.Send(
            It.Is<GetMyCourseSessionsQuery>(query =>
                query.From == request.From &&
                query.To == request.To &&
                query.Statuses!.SequenceEqual(new[] { CourseSessionStatus.Scheduled, CourseSessionStatus.Live })),
            It.IsAny<CancellationToken>()));

        endpoint.HttpContext.Response.Body.Position = 0;
        var response = await JsonSerializer.DeserializeAsync<GetMyCourseSessionsResponse>(
            endpoint.HttpContext.Response.Body,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var item = Assert.Single(response!.Sessions);
        Assert.Equal(session.Id, item.Id);
        Assert.Equal("Algebra", item.CourseTitle);
        Assert.Equal("Ana Teacher", item.TeacherDisplayName);
        Assert.Equal("Live", item.Status);
        Assert.Equal(classroomId, item.LiveClassroomId);
        Assert.True(item.IsTeaching);
    }

    [Fact]
    public async Task Handle_NoStatus_SendsNoStatuses()
    {
        sender
            .Setup(x => x.Send(It.IsAny<GetMyCourseSessionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetMyCourseSessionsResult.Success([]));
        var endpoint = Factory.Create<GetMyCourseSessionsEndpoint>(sender.Object);

        await endpoint.HandleAsync(new GetMyCourseSessionsRequest { From = Now, To = Now.AddDays(1) }, CancellationToken.None);

        sender.Verify(x => x.Send(
            It.Is<GetMyCourseSessionsQuery>(query => query.Statuses == null),
            It.IsAny<CancellationToken>()));
    }

    [Theory]
    [InlineData("Nope")]
    [InlineData("1")]
    [InlineData("")]
    public async Task Handle_UnknownStatus_Returns400WithoutSending(string status)
    {
        var endpoint = Factory.Create<GetMyCourseSessionsEndpoint>(sender.Object);
        endpoint.HttpContext.Response.Body = new MemoryStream();

        await endpoint.HandleAsync(
            new GetMyCourseSessionsRequest { From = Now, To = Now.AddDays(1), Status = ["Live", status] },
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, endpoint.HttpContext.Response.StatusCode);
        sender.Verify(
            x => x.Send(It.IsAny<GetMyCourseSessionsQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_Forbidden_Returns403()
    {
        sender
            .Setup(x => x.Send(It.IsAny<GetMyCourseSessionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetMyCourseSessionsResult.Failure(GetMyCourseSessionsError.Forbidden));
        var endpoint = Factory.Create<GetMyCourseSessionsEndpoint>(sender.Object);

        await endpoint.HandleAsync(new GetMyCourseSessionsRequest { From = Now, To = Now.AddDays(1) }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status403Forbidden, endpoint.HttpContext.Response.StatusCode);
    }
}
