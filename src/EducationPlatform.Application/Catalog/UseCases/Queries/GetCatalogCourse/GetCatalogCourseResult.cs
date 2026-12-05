using EducationPlatform.Application.Catalog.DTO;

namespace EducationPlatform.Application.Catalog.UseCases.Queries.GetCatalogCourse;

public sealed record GetCatalogCourseResult(
    CatalogCourseDetails? Course,
    GetCatalogCourseError? Error)
{
    public bool Succeeded => Course is not null;

    public static GetCatalogCourseResult Success(CatalogCourseDetails course) =>
        new(course, null);

    public static GetCatalogCourseResult Failure(GetCatalogCourseError error) =>
        new(null, error);
}
