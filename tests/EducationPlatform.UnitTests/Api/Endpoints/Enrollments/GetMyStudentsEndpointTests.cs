using EducationPlatform.Api.Endpoints.Enrollments;
using EducationPlatform.Api.Endpoints.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.UseCases.Queries.GetTeacherStudents;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Api.Endpoints.Profiles;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.Enrollments;

/// <summary>018 contracts/teacher-students-api.md.</summary>
public sealed class GetMyStudentsEndpointTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 10, 0, 0, TimeSpan.Zero);

    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task Handle_Success_Returns200WithStudentsCoursesAndPaging()
    {
        var studentId = Guid.NewGuid();
        var algebra = Guid.NewGuid();
        var geometry = Guid.NewGuid();
        var student = new TeacherStudent(
            studentId,
            "Ion Rusu",
            null,
            "avatars/ion.webp",
            false,
            Now.AddDays(-60),
            [
                new TeacherStudentCourse(algebra, "Algebra I", CourseStatus.Published, EnrollmentStatus.Active, Now.AddDays(-30), null, false),
                new TeacherStudentCourse(geometry, "Geometry", CourseStatus.Archived, EnrollmentStatus.Withdrawn, Now.AddDays(-60), Now.AddDays(-5), true),
            ]);
        sender
            .Setup(x => x.Send(It.IsAny<GetTeacherStudentsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetTeacherStudentsResult.Success(
                [student],
                [new TeacherCourseOption(geometry, "Geometry", CourseStatus.Archived)],
                21,
                2,
                10));
        var endpoint = TestAvatarUrls.Endpoint<GetMyStudentsEndpoint>(sender.Object);

        await endpoint.HandleAsync(
            new GetMyStudentsRequest { Search = "ion", CourseId = algebra, Status = "eNrOlLeD", Page = 2, PageSize = 10 },
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        var response = endpoint.Response;
        Assert.Equal(2, response.Page);
        Assert.Equal(10, response.PageSize);
        Assert.Equal(21, response.TotalCount);
        Assert.Equal(3, response.TotalPages);

        var item = Assert.Single(response.Items);
        Assert.Equal(studentId, item.StudentId);
        Assert.Equal("Ion Rusu", item.DisplayName);
        Assert.Null(item.Email);
        Assert.Equal("https://storage.test/avatars/ion.webp", item.AvatarUrl);
        Assert.False(item.IsActive);
        Assert.Equal(Now.AddDays(-60), item.FirstEnrolledAt);
        Assert.Collection(
            item.Courses,
            course =>
            {
                Assert.Equal("Algebra I", course.CourseTitle);
                Assert.Equal("Published", course.CourseStatus);
                Assert.Equal("Active", course.EnrollmentStatus);
                Assert.False(course.WasRemoved);
            },
            course =>
            {
                Assert.Equal("Archived", course.CourseStatus);
                Assert.Equal("Withdrawn", course.EnrollmentStatus);
                Assert.Equal(Now.AddDays(-5), course.WithdrawnAt);
                Assert.True(course.WasRemoved);
            });

        var option = Assert.Single(response.Courses);
        Assert.Equal(geometry, option.CourseId);
        Assert.Equal("Archived", option.Status);

        sender.Verify(
            x => x.Send(
                It.Is<GetTeacherStudentsQuery>(q =>
                    q.Search == "ion" &&
                    q.CourseId == algebra &&
                    q.Status == TeacherStudentStatusFilter.Enrolled &&
                    q.Page == 2 &&
                    q.PageSize == 10),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(null, TeacherStudentStatusFilter.All)]
    [InlineData("ALL", TeacherStudentStatusFilter.All)]
    [InlineData("left", TeacherStudentStatusFilter.Left)]
    public async Task Handle_StatusNames_AreParsedIgnoringCase(string? status, TeacherStudentStatusFilter expected)
    {
        ArrangeEmptySuccess();
        var endpoint = TestAvatarUrls.Endpoint<GetMyStudentsEndpoint>(sender.Object);

        await endpoint.HandleAsync(new GetMyStudentsRequest { Status = status }, CancellationToken.None);

        sender.Verify(
            x => x.Send(It.Is<GetTeacherStudentsQuery>(q => q.Status == expected), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData("bad")]
    [InlineData("1")]
    public async Task Handle_UnknownStatus_Returns400WithoutSending(string status)
    {
        var endpoint = TestAvatarUrls.Endpoint<GetMyStudentsEndpoint>(sender.Object);
        endpoint.HttpContext.Response.Body = new MemoryStream();

        await endpoint.HandleAsync(new GetMyStudentsRequest { Status = status }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, endpoint.HttpContext.Response.StatusCode);
        sender.Verify(
            x => x.Send(It.IsAny<GetTeacherStudentsQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_Forbidden_Returns403()
    {
        sender
            .Setup(x => x.Send(It.IsAny<GetTeacherStudentsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetTeacherStudentsResult.Failure(GetTeacherStudentsError.Forbidden));
        var endpoint = TestAvatarUrls.Endpoint<GetMyStudentsEndpoint>(sender.Object);

        await endpoint.HandleAsync(new GetMyStudentsRequest(), CancellationToken.None);

        Assert.Equal(StatusCodes.Status403Forbidden, endpoint.HttpContext.Response.StatusCode);
    }

    private void ArrangeEmptySuccess() =>
        sender
            .Setup(x => x.Send(It.IsAny<GetTeacherStudentsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetTeacherStudentsResult.Success([], [], 0, 1, 20));
}
