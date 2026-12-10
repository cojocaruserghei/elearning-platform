using EducationPlatform.Api.Endpoints.Courses;
using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.Models;
using EducationPlatform.Application.Courses.UseCases.Queries.GetCourseTeacherClashes;
using EducationPlatform.Domain.Enums;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.Courses;

public sealed class GetCourseTeacherClashesEndpointTests
{
    [Fact]
    public async Task HandleAsync_Success_Returns200WithTheClashes()
    {
        var start = new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);
        var clash = new TeacherClash(
            new ClashSession(Guid.NewGuid(), "Week 3", start, start.AddHours(1)),
            new ClashSession(Guid.NewGuid(), "Lab 2", start.AddMinutes(30), start.AddHours(2)),
            CourseSessionStatus.Live,
            Guid.NewGuid(),
            "Physics");

        var endpoint = Factory.Create<GetCourseTeacherClashesEndpoint>(
            SenderReturning(GetCourseTeacherClashesResult.Success([clash])));

        await endpoint.HandleAsync(new GetCourseTeacherClashesRequest { Id = Guid.NewGuid(), TeacherId = Guid.NewGuid() }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        var item = Assert.Single(endpoint.Response.Items);
        Assert.Equal("Week 3", item.Session.Title);
        Assert.Equal("Lab 2", item.ClashingSession.Title);
        Assert.Equal("Live", item.ClashingSession.Status);
        Assert.Equal("Physics", item.ClashingSession.CourseTitle);
    }

    [Theory]
    [InlineData(GetCourseTeacherClashesError.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(GetCourseTeacherClashesError.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(GetCourseTeacherClashesError.InvalidTeacher, StatusCodes.Status400BadRequest)]
    public async Task HandleAsync_Failure_ReturnsMatchingStatus(GetCourseTeacherClashesError error, int expectedStatus)
    {
        var endpoint = Factory.Create<GetCourseTeacherClashesEndpoint>(
            SenderReturning(GetCourseTeacherClashesResult.Failure(error)));
        endpoint.HttpContext.Response.Body = new MemoryStream();

        await endpoint.HandleAsync(new GetCourseTeacherClashesRequest { Id = Guid.NewGuid(), TeacherId = Guid.NewGuid() }, CancellationToken.None);

        Assert.Equal(expectedStatus, endpoint.HttpContext.Response.StatusCode);
    }

    private static ISender SenderReturning(GetCourseTeacherClashesResult result)
    {
        var sender = new Mock<ISender>();
        sender
            .Setup(x => x.Send(It.IsAny<GetCourseTeacherClashesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
        return sender.Object;
    }
}
