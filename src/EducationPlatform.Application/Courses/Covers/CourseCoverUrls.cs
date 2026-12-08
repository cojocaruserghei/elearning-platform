using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Courses.Covers;

/// <summary>
/// Picks the URL of a course cover (019 research R5): the public, cacheable route for a Published course,
/// otherwise a signed storage link valid for <see cref="CourseCoverOptions.SignedLinkMinutes"/>. A new
/// cover has a new ID, so a URL never shows an old picture (FR-012).
/// </summary>
public sealed class CourseCoverUrls(IFileStorage storage, CourseCoverOptions options)
{
    /// <summary>The public route's path; the client prefixes the API base URL.</summary>
    public const string PublicPathPrefix = "/api/public/course-covers";

    public string? For(Guid courseId, Guid? coverId, CourseStatus courseStatus, CourseCoverSize size)
    {
        if (coverId is not { } id)
        {
            return null;
        }

        if (courseStatus == CourseStatus.Published)
        {
            return PublicPath(courseId, id, size);
        }

        return storage.GetStreamUrl(
                StorageKeys.CourseCover(courseId, id, size),
                CourseCoverRules.ContentType,
                TimeSpan.FromMinutes(options.SignedLinkMinutes))
            .Url.AbsoluteUri;
    }

    /// <summary>
    /// The public route of a Published course's cover, or null without a cover. Needs no storage, so the
    /// catalog, which lists Published courses only, can build it directly.
    /// </summary>
    public static string? PublicPath(Guid courseId, Guid? coverId, CourseCoverSize size) =>
        coverId is { } id ? $"{PublicPathPrefix}/{courseId:D}/{id:D}/{SizeName(size)}" : null;

    /// <summary>The size's name in the public route: <c>card</c> or <c>banner</c>.</summary>
    public static string SizeName(CourseCoverSize size) => size == CourseCoverSize.Banner ? "banner" : "card";

    /// <summary>Reads a size name from the public route; false for anything else.</summary>
    public static bool TryParseSize(string? name, out CourseCoverSize size)
    {
        switch (name)
        {
            case "card":
                size = CourseCoverSize.Card;
                return true;
            case "banner":
                size = CourseCoverSize.Banner;
                return true;
            default:
                size = default;
                return false;
        }
    }
}
