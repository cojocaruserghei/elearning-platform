using EducationPlatform.Api.Endpoints.Courses;
using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.Models;
using EducationPlatform.Application.Courses.UseCases.Queries.GetCourseById;
using EducationPlatform.Domain.Entities;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using EducationPlatform.UnitTests.Application.Courses.Covers;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.Courses;

public sealed class GetCourseByIdEndpointTests
{
    [Fact]
    public async Task HandleAsync_WhenCourseIsVisible_Returns200WithTheMappedCourse()
    {
        // Arrange
        var now = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        var course = Course.Create("Test Course", "Description", Guid.NewGuid(), now);
        course.Archive(now.AddMinutes(5));

        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.Is<GetCourseByIdQuery>(query => query.Id == course.Id),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CourseDetails(course, "Ana Teacher", true));

        var endpoint = Factory.Create<GetCourseByIdEndpoint>(
            sender.Object,
            CoverTestKit.Urls(),
            CoverTestKit.User(Guid.NewGuid(), "Admin").Object);

        // Act
        await endpoint.HandleAsync(
            new GetCourseByIdRequest { Id = course.Id },
            CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        Assert.NotNull(endpoint.Response);
        Assert.Equal(course.Id, endpoint.Response.Id);
        Assert.Equal("Test Course", endpoint.Response.Title);
        Assert.Equal("Description", endpoint.Response.Description);
        Assert.Equal(course.TeacherId, endpoint.Response.TeacherId);
        Assert.Equal("Archived", endpoint.Response.Status);
        Assert.Equal(now, endpoint.Response.CreatedAt);
        Assert.Equal(now.AddMinutes(5), endpoint.Response.UpdatedAt);
        Assert.Equal("Ana Teacher", endpoint.Response.TeacherDisplayName);
        Assert.True(endpoint.Response.TeacherIsActive);
    }

    [Fact]
    public async Task HandleAsync_WhenHandlerReturnsNull_Returns404()
    {
        // Arrange
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(It.IsAny<GetCourseByIdQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CourseDetails?)null);

        var endpoint = Factory.Create<GetCourseByIdEndpoint>(
            sender.Object,
            CoverTestKit.Urls(),
            CoverTestKit.User(Guid.NewGuid(), "Admin").Object);

        // Act
        await endpoint.HandleAsync(
            new GetCourseByIdRequest { Id = Guid.NewGuid() },
            CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status404NotFound, endpoint.HttpContext.Response.StatusCode);
    }

    // 019 contracts: cover URLs for everyone who sees the course; the upload status only for managers.
    [Theory]
    [InlineData("Admin", true)]
    [InlineData("Student", false)]
    public async Task HandleAsync_MapsTheCover_AndShowsTheUploadStatusToManagersOnly(string role, bool seesStatus)
    {
        var now = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        var coverId = Guid.NewGuid();
        var course = CoverTestKit.WithCover(Course.Create("Algebra", null, Guid.NewGuid(), now), coverId);
        course.Publish(now);
        course.StartCoverUpload(Guid.NewGuid(), CoverTestKit.Crop, now);

        var sender = new Mock<ISender>();
        sender
            .Setup(x => x.Send(It.IsAny<GetCourseByIdQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CourseDetails(course, "Ana Teacher", true));

        var endpoint = Factory.Create<GetCourseByIdEndpoint>(
            sender.Object,
            CoverTestKit.Urls(),
            CoverTestKit.User(Guid.NewGuid(), role).Object);

        await endpoint.HandleAsync(new GetCourseByIdRequest { Id = course.Id }, CancellationToken.None);

        Assert.Equal($"/api/public/course-covers/{course.Id}/{coverId}/card", endpoint.Response.CoverUrl);
        Assert.Equal($"/api/public/course-covers/{course.Id}/{coverId}/banner", endpoint.Response.CoverBannerUrl);
        Assert.Equal(seesStatus ? "Scanning" : null, endpoint.Response.CoverUploadStatus);
    }

    [Fact]
    public async Task HandleAsync_DraftCover_IsASignedLink()
    {
        var now = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        var teacherId = Guid.NewGuid();
        var coverId = Guid.NewGuid();
        var course = CoverTestKit.WithCover(Course.Create("Algebra", null, teacherId, now), coverId);

        var sender = new Mock<ISender>();
        sender
            .Setup(x => x.Send(It.IsAny<GetCourseByIdQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CourseDetails(course, "Ana Teacher", true));

        var endpoint = Factory.Create<GetCourseByIdEndpoint>(
            sender.Object,
            CoverTestKit.Urls(),
            CoverTestKit.User(teacherId, "Teacher").Object);

        await endpoint.HandleAsync(new GetCourseByIdRequest { Id = course.Id }, CancellationToken.None);

        Assert.Equal($"https://storage.test/courses/{course.Id}/covers/{coverId}/card.webp", endpoint.Response.CoverUrl);
        Assert.Null(endpoint.Response.CoverUploadStatus);
    }
}
