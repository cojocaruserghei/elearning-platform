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
    public async Task<UpdateCourseDetailsResult> Handle(UpdateCourseDetailsCommand request, CancellationToken cancellationToken)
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
