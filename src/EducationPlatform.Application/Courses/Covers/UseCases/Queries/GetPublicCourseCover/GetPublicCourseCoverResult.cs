using EducationPlatform.Application.Common.Storage;

namespace EducationPlatform.Application.Courses.Covers.UseCases.Queries.GetPublicCourseCover;

/// <summary>The open picture on success; the caller disposes <paramref name="Content"/>.</summary>
public sealed record GetPublicCourseCoverResult(
    Stream? Content,
    CourseCoverSize? Size,
    GetPublicCourseCoverError? Error)
{
    public bool Succeeded => Content is not null;

    public static GetPublicCourseCoverResult Success(Stream content, CourseCoverSize size) => new(content, size, null);

    public static GetPublicCourseCoverResult Failure(GetPublicCourseCoverError error) => new(null, null, error);
}
