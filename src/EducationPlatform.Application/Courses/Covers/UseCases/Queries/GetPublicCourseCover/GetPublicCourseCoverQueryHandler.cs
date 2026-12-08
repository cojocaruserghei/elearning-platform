using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.Covers.UseCases.Queries.GetPublicCourseCover;

/// <summary>
/// Opens a cover for the anonymous route (019 research R5) only when the course is Published and
/// <see cref="GetPublicCourseCoverQuery.CoverId"/> is its current cover. Anything else is NotFound, so an
/// unpublished or replaced cover stops being served at once (FR-011).
/// </summary>
public sealed class GetPublicCourseCoverQueryHandler(ICourseRepository courses, IFileStorage storage)
    : IRequestHandler<GetPublicCourseCoverQuery, GetPublicCourseCoverResult>
{
    public async Task<GetPublicCourseCoverResult> Handle(
        GetPublicCourseCoverQuery request,
        CancellationToken cancellationToken)
    {
        if (!CourseCoverUrls.TryParseSize(request.Size, out var size) ||
            request.CourseId == Guid.Empty ||
            request.CoverId == Guid.Empty)
        {
            return GetPublicCourseCoverResult.Failure(GetPublicCourseCoverError.NotFound);
        }

        var state = await courses.GetCoverStateAsync(request.CourseId, cancellationToken);
        if (state is null || state.Status != CourseStatus.Published || state.CoverId != request.CoverId)
        {
            return GetPublicCourseCoverResult.Failure(GetPublicCourseCoverError.NotFound);
        }

        try
        {
            var content = await storage.OpenReadAsync(
                StorageKeys.CourseCover(request.CourseId, request.CoverId, size),
                cancellationToken);
            return GetPublicCourseCoverResult.Success(content, size);
        }
        catch (FileNotFoundException)
        {
            return GetPublicCourseCoverResult.Failure(GetPublicCourseCoverError.NotFound);
        }
    }
}
