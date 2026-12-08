using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Application.Courses.Covers;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.UnitTests.Application.Courses.Covers;

public sealed class CourseCoverUrlsTests
{
    private static readonly Guid CourseId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid CoverId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Theory]
    [InlineData(CourseStatus.Draft)]
    [InlineData(CourseStatus.Published)]
    [InlineData(CourseStatus.Archived)]
    public void No_cover_gives_null(CourseStatus status)
    {
        Assert.Null(CoverTestKit.Urls().For(CourseId, null, status, CourseCoverSize.Card));
    }

    [Theory]
    [InlineData(CourseCoverSize.Card, "card")]
    [InlineData(CourseCoverSize.Banner, "banner")]
    public void A_published_course_gets_the_public_path(CourseCoverSize size, string name)
    {
        var url = CoverTestKit.Urls().For(CourseId, CoverId, CourseStatus.Published, size);

        Assert.Equal($"/api/public/course-covers/{CourseId}/{CoverId}/{name}", url);
    }

    [Theory]
    [InlineData(CourseStatus.Draft)]
    [InlineData(CourseStatus.Archived)]
    public void Other_courses_get_a_signed_link(CourseStatus status)
    {
        var url = CoverTestKit.Urls().For(CourseId, CoverId, status, CourseCoverSize.Banner);

        Assert.Equal($"https://storage.test/courses/{CourseId}/covers/{CoverId}/banner.webp", url);
    }

    [Theory]
    [InlineData("card", true)]
    [InlineData("banner", true)]
    [InlineData("Card", false)]
    [InlineData("original", false)]
    [InlineData("", false)]
    public void TryParseSize_accepts_only_the_two_names(string name, bool expected)
    {
        Assert.Equal(expected, CourseCoverUrls.TryParseSize(name, out _));
    }
}
