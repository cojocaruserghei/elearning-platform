using EducationPlatform.Application.Catalog.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Catalog.UseCases.Queries.GetCatalogCourse;

public sealed class GetCatalogCourseQueryHandler(
    ICatalogReadRepository catalogReadRepository,
    TimeProvider timeProvider)
    : IRequestHandler<GetCatalogCourseQuery, GetCatalogCourseResult>
{
    public async Task<GetCatalogCourseResult> Handle(
        GetCatalogCourseQuery request,
        CancellationToken cancellationToken)
    {
        var course = await catalogReadRepository.GetPublishedCourseAsync(
            request.CourseId,
            timeProvider.GetUtcNow(),
            cancellationToken);

        return course is null
            ? GetCatalogCourseResult.Failure(GetCatalogCourseError.NotFound)
            : GetCatalogCourseResult.Success(course);
    }
}
