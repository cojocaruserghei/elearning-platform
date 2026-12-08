using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Application.Courses.Covers.UseCases.Queries.GetPublicCourseCover;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Models;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses.Covers;

public sealed class GetPublicCourseCoverQueryHandlerTests
{
    private readonly Guid courseId = Guid.NewGuid();
    private readonly Guid coverId = Guid.NewGuid();
    private readonly Mock<ICourseRepository> courses = new();
    private readonly Mock<IFileStorage> storage = new();

    private Task<GetPublicCourseCoverResult> RunAsync(Guid? cover = null, string size = "card") =>
        new GetPublicCourseCoverQueryHandler(courses.Object, storage.Object)
            .Handle(new GetPublicCourseCoverQuery(courseId, cover ?? coverId, size), CancellationToken.None);

    private void State(CourseStatus status, Guid? current) =>
        courses
            .Setup(x => x.GetCoverStateAsync(courseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CourseCoverState(status, current));

    [Theory]
    [InlineData("card", CourseCoverSize.Card)]
    [InlineData("banner", CourseCoverSize.Banner)]
    public async Task A_published_courses_current_cover_is_opened(string size, CourseCoverSize expected)
    {
        State(CourseStatus.Published, coverId);
        var picture = new MemoryStream([1, 2, 3]);
        storage
            .Setup(x => x.OpenReadAsync(StorageKeys.CourseCover(courseId, coverId, expected), It.IsAny<CancellationToken>()))
            .ReturnsAsync(picture);

        var result = await RunAsync(size: size);

        Assert.True(result.Succeeded);
        Assert.Same(picture, result.Content);
        Assert.Equal(expected, result.Size);
    }

    [Theory]
    [InlineData(CourseStatus.Draft)]
    [InlineData(CourseStatus.Archived)]
    public async Task A_course_that_is_not_published_is_not_found(CourseStatus status)
    {
        State(status, coverId);

        Assert.Equal(GetPublicCourseCoverError.NotFound, (await RunAsync()).Error);
        storage.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task An_unknown_course_is_not_found()
    {
        Assert.Equal(GetPublicCourseCoverError.NotFound, (await RunAsync()).Error);
    }

    [Fact]
    public async Task An_old_cover_is_not_found()
    {
        State(CourseStatus.Published, Guid.NewGuid());

        Assert.Equal(GetPublicCourseCoverError.NotFound, (await RunAsync()).Error);
    }

    [Theory]
    [InlineData("original")]
    [InlineData("Card")]
    [InlineData("")]
    public async Task A_bad_size_is_not_found(string size)
    {
        State(CourseStatus.Published, coverId);

        Assert.Equal(GetPublicCourseCoverError.NotFound, (await RunAsync(size: size)).Error);
        courses.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task A_missing_file_is_not_found()
    {
        State(CourseStatus.Published, coverId);
        storage
            .Setup(x => x.OpenReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new FileNotFoundException());

        Assert.Equal(GetPublicCourseCoverError.NotFound, (await RunAsync()).Error);
    }
}
