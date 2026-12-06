using System.Text.Json;
using EducationPlatform.Api.Endpoints.Enrollments;
using EducationPlatform.Api.Endpoints.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.UseCases.Queries.GetCourseRoster;
using EducationPlatform.Application.Enrollments.UseCases.Queries.GetStudentEnrollments;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.Enrollments;

/// <summary>The course roster (FR-009c) and a student's enrollments (FR-009d).</summary>
public sealed class EnrollmentListEndpointsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Roster_Succeeds_Returns200WithEntriesAndPaging()
    {
        // Arrange
        var courseId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var sender = new Mock<ISender>();
        sender
            .Setup(x => x.Send(It.IsAny<GetCourseRosterQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetCourseRosterResult.Success(
                [new CourseRosterEntry(studentId, "Ana", null, EnrollmentStatus.Withdrawn, Now.AddDays(-3), Now, true)],
                21,
                2,
                10));
        var endpoint = CreateEndpoint<GetCourseRosterEndpoint>(sender.Object, out var body);

        // Act
        await endpoint.HandleAsync(
            new GetCourseRosterRequest { Id = courseId, PageNumber = 2, PageSize = 10 },
            CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        body.Position = 0;
        var response = await JsonSerializer.DeserializeAsync<GetCourseRosterResponse>(body, Json);
        Assert.NotNull(response);
        Assert.Equal(3, response.TotalPages);
        var entry = Assert.Single(response.Items);
        Assert.Equal(studentId, entry.StudentId);
        Assert.Equal("Ana", entry.DisplayName);
        Assert.Null(entry.Email);
        Assert.Equal("Withdrawn", entry.Status);
        Assert.Equal(Now, entry.WithdrawnAt);
        Assert.True(entry.IsBlocked);
        sender.Verify(
            x => x.Send(
                It.Is<GetCourseRosterQuery>(q => q.CourseId == courseId && q.PageNumber == 2 && q.PageSize == 10),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(GetCourseRosterError.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(GetCourseRosterError.CourseNotFound, StatusCodes.Status404NotFound)]
    public async Task Roster_Error_MapsToStatus(GetCourseRosterError error, int expectedStatus)
    {
        // Arrange
        var sender = new Mock<ISender>();
        sender
            .Setup(x => x.Send(It.IsAny<GetCourseRosterQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetCourseRosterResult.Failure(error));
        var endpoint = CreateEndpoint<GetCourseRosterEndpoint>(sender.Object, out _);

        // Act
        await endpoint.HandleAsync(new GetCourseRosterRequest { Id = Guid.NewGuid() }, CancellationToken.None);

        // Assert
        Assert.Equal(expectedStatus, endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task StudentEnrollments_Succeeds_Returns200WithCourseStatus()
    {
        // Arrange
        var studentId = Guid.NewGuid();
        var enrollment = Enrollment.Create(Guid.NewGuid(), studentId, Now);
        var sender = new Mock<ISender>();
        sender
            .Setup(x => x.Send(It.IsAny<GetStudentEnrollmentsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetStudentEnrollmentsResult.Success(
                [new EnrollmentWithCourse(enrollment, "Algebra", "Numbers", CourseStatus.Archived)],
                1,
                1,
                20));
        var endpoint = CreateEndpoint<GetStudentEnrollmentsEndpoint>(sender.Object, out var body);

        // Act
        await endpoint.HandleAsync(new GetStudentEnrollmentsRequest { Id = studentId }, CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        body.Position = 0;
        var response = await JsonSerializer.DeserializeAsync<GetStudentEnrollmentsResponse>(body, Json);
        Assert.NotNull(response);
        Assert.Equal(1, response.TotalPages);
        var item = Assert.Single(response.Items);
        Assert.Equal(enrollment.Id, item.Id);
        Assert.Equal("Algebra", item.CourseTitle);
        Assert.Equal("Archived", item.CourseStatus);
        Assert.Equal("Active", item.Status);
        sender.Verify(
            x => x.Send(
                It.Is<GetStudentEnrollmentsQuery>(q => q.StudentId == studentId && q.PageNumber == 1 && q.PageSize == 20),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task StudentEnrollments_NotFound_Returns404()
    {
        // Arrange
        var sender = new Mock<ISender>();
        sender
            .Setup(x => x.Send(It.IsAny<GetStudentEnrollmentsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetStudentEnrollmentsResult.Failure(GetStudentEnrollmentsError.NotFound));
        var endpoint = CreateEndpoint<GetStudentEnrollmentsEndpoint>(sender.Object, out _);

        // Act
        await endpoint.HandleAsync(new GetStudentEnrollmentsRequest { Id = Guid.NewGuid() }, CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status404NotFound, endpoint.HttpContext.Response.StatusCode);
    }

    private static TEndpoint CreateEndpoint<TEndpoint>(ISender sender, out MemoryStream body)
        where TEndpoint : class, IEndpoint
    {
        var endpoint = EducationPlatform.UnitTests.Api.Endpoints.Profiles.TestAvatarUrls.Endpoint<TEndpoint>(sender);
        body = new MemoryStream();
        endpoint.HttpContext.Response.Body = body;
        return endpoint;
    }
}
