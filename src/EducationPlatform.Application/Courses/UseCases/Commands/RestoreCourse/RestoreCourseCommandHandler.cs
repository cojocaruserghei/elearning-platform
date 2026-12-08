using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Commands.RestoreCourse;

/// <summary>
/// Admin-only: moves an archived course back to Draft. Sessions cancelled by archiving stay
/// cancelled, and enrollments are left as they are (FR-007a).
/// </summary>
public sealed class RestoreCourseCommandHandler(
    IUnitOfWork unitOfWork,
    ICourseRepository courseRepository,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<RestoreCourseCommand, RestoreCourseResult>
{
    private const int Attempts = 2;

    /// <summary>
    /// Runs the change, and once more after re-reading the course when a concurrent write (for example a
    /// finishing cover job) changed it first (019 research R7).
    /// </summary>
    public async Task<RestoreCourseResult> Handle(
        RestoreCourseCommand request,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await HandleOnceAsync(request, cancellationToken);
            }
            catch (ConcurrencyConflictException) when (attempt < Attempts)
            {
                unitOfWork.DiscardChanges();
            }
        }
    }

    private async Task<RestoreCourseResult> HandleOnceAsync(
        RestoreCourseCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated ||
            currentUser.UserId is null ||
            !currentUser.IsInRole("Admin"))
        {
            return RestoreCourseResult.Failure(
                RestoreCourseError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (course is null)
        {
            return RestoreCourseResult.Failure(
                RestoreCourseError.NotFound);
        }

        if (course.Status != CourseStatus.Archived)
        {
            return RestoreCourseResult.Failure(
                RestoreCourseError.InvalidStatus);
        }

        course.Restore(timeProvider.GetUtcNow());

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return RestoreCourseResult.Success(course);
    }
}
