using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Covers;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses.Covers;

/// <summary>Shared builders for the 019 course cover tests.</summary>
internal static class CoverTestKit
{
    public static readonly DateTimeOffset Now = new(2026, 12, 7, 10, 0, 0, TimeSpan.Zero);

    public static readonly CoverCropArea Crop = CoverCropArea.Create(0, 0, 1280, 720);

    public static Course NewCourse(Guid teacherId, CourseStatus status = CourseStatus.Draft)
    {
        var course = Course.Create("Algebra", null, teacherId, Now.AddDays(-1));
        if (status == CourseStatus.Published)
        {
            course.Publish(Now.AddDays(-1));
        }
        else if (status == CourseStatus.Archived)
        {
            course.Archive(Now.AddDays(-1));
        }

        return course;
    }

    /// <summary>A course whose cover is <paramref name="coverId"/>.</summary>
    public static Course WithCover(Course course, Guid coverId)
    {
        course.StartCoverUpload(coverId, Crop, Now.AddHours(-1));
        course.CompleteCoverUpload(coverId, Now.AddHours(-1), out _);
        return course;
    }

    public static Mock<ICurrentUser> User(Guid userId, params string[] roles)
    {
        var user = new Mock<ICurrentUser>();
        user.SetupGet(x => x.IsAuthenticated).Returns(true);
        user.SetupGet(x => x.UserId).Returns(userId);
        user.Setup(x => x.IsInRole(It.IsAny<string>())).Returns<string>(roles.Contains);
        return user;
    }

    /// <summary>URLs whose signed links are <c>https://storage.test/{key}</c>.</summary>
    public static CourseCoverUrls Urls()
    {
        var storage = new Mock<IFileStorage>();
        storage
            .Setup(x => x.GetStreamUrl(It.IsAny<string>(), CourseCoverRules.ContentType, TimeSpan.FromMinutes(60)))
            .Returns<string, string, TimeSpan>((key, _, _) =>
                new SignedUrl(new Uri("https://storage.test/" + key), DateTimeOffset.UnixEpoch));
        return new CourseCoverUrls(storage.Object, new CourseCoverOptions());
    }

    /// <summary>Raw bytes with the first bytes of a JPEG, enough for the magic-byte check.</summary>
    public static MemoryStream JpegBytes(int length = 64)
    {
        var bytes = new byte[length];
        bytes[0] = 0xFF;
        bytes[1] = 0xD8;
        bytes[2] = 0xFF;
        bytes[3] = 0xE0;
        return new MemoryStream(bytes);
    }
}
