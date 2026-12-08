using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Commands.UpdateCourseDetails;

public sealed class UpdateCourseDetailsCommandHandler(
        IUnitOfWork unitOfWork,
        ICourseRepository courseRepository,
        ICurrentUser currentUser,
        TimeProvider timeProvider
    ) : IRequestHandler<UpdateCourseDetailsCommand, UpdateCourseDetailsResult>
{
    private const int Attempts = 2;

    /// <summary>
    /// Runs the change, and once more after re-reading the course when a concurrent write (for example a
    /// finishing cover job) changed it first (019 research R7).
    /// </summary>
    public async Task<UpdateCourseDetailsResult> Handle(
        UpdateCourseDetailsCommand request,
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

    private async Task<UpdateCourseDetailsResult> HandleOnceAsync(
        UpdateCourseDetailsCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId == null)
        {
            return UpdateCourseDetailsResult.Failure(UpdateCourseDetailsError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(request.Id, cancellationToken);
        if (course is null)
            return UpdateCourseDetailsResult.Failure(UpdateCourseDetailsError.NotFound);

        var isAdmin = currentUser.IsInRole("Admin");

        var isOwnerTeacher =
            currentUser.IsInRole("Teacher") &&
            course.TeacherId == currentUser.UserId.Value;

        if (!isAdmin && !isOwnerTeacher)
        {
            return UpdateCourseDetailsResult.Failure(UpdateCourseDetailsError.Forbidden);
        }

        if (course.Status == CourseStatus.Archived)
        {
            return UpdateCourseDetailsResult.Failure(UpdateCourseDetailsError.Archived);
        }
        course.UpdateDetails(
            request.Title,
            request.Description,
            timeProvider.GetUtcNow());

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return UpdateCourseDetailsResult.Success(course);

    }
}
