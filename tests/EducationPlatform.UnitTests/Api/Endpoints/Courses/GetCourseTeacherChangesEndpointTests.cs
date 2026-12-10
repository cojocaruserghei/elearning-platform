using EducationPlatform.Api.Endpoints.Courses;
using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.Models;
using EducationPlatform.Application.Courses.UseCases.Queries.GetCourseTeacherChanges;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.Courses;

public sealed class GetCourseTeacherChangesEndpointTests
{
    [Fact]
    public async Task HandleAsync_Success_Returns200WithTheHistory()
    {
        var change = new CourseTeacherChangeItem(
            Guid.NewGuid(),
            new DateTimeOffset(2026, 12, 9, 14, 2, 11, TimeSpan.Zero),
            new HistoryUser(Guid.NewGuid(), "Admin One"),
            new HistoryUser(Guid.NewGuid(), "Teacher A"),
            new HistoryUser(Guid.NewGuid(), null));

        var endpoint = Factory.Create<GetCourseTeacherChangesEndpoint>(
            SenderReturning(GetCourseTeacherChangesResult.Success([change])));

        await endpoint.HandleAsync(new GetCourseTeacherChangesRequest { Id = Guid.NewGuid() }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        var item = Assert.Single(endpoint.Response.Items);
        Assert.Equal(change.Id, item.Id);
        Assert.Equal("Admin One", item.ChangedBy.DisplayName);
        Assert.Equal("Teacher A", item.PreviousTeacher.DisplayName);
        Assert.Null(item.NewTeacher.DisplayName);
    }

    [Theory]
    [InlineData(GetCourseTeacherChangesError.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(GetCourseTeacherChangesError.NotFound, StatusCodes.Status404NotFound)]
    public async Task HandleAsync_Failure_ReturnsMatchingStatus(GetCourseTeacherChangesError error, int expectedStatus)
    {
        var endpoint = Factory.Create<GetCourseTeacherChangesEndpoint>(
            SenderReturning(GetCourseTeacherChangesResult.Failure(error)));

        await endpoint.HandleAsync(new GetCourseTeacherChangesRequest { Id = Guid.NewGuid() }, CancellationToken.None);

        Assert.Equal(expectedStatus, endpoint.HttpContext.Response.StatusCode);
    }

    private static ISender SenderReturning(GetCourseTeacherChangesResult result)
    {
        var sender = new Mock<ISender>();
        sender
            .Setup(x => x.Send(It.IsAny<GetCourseTeacherChangesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
        return sender.Object;
    }
}
