using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Commands.UpdateCourseDetails;

public class UpdateCourseDetailsCommandHandler(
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
            return UpdateCourseDetailsResult.Failure("Authentication is required.");
        }

        var course = await courseRepository.GetByIdAsync(request.Id, cancellationToken);
        if (course is null)
            return UpdateCourseDetailsResult.Failure("Course was not found.");

        var isAdmin = currentUser.IsInRole("Admin");

        var isOwnerTeacher =
            currentUser.IsInRole("Teacher") &&
            course.TeacherId == currentUser.UserId.Value;

        if (!isAdmin && !isOwnerTeacher)
        {
            return UpdateCourseDetailsResult.Failure(
                "You are not authorized to update this course.");
        }

        if (course.Status == CourseStatus.Archived)
        {
            return UpdateCourseDetailsResult.Failure(
                "Archived courses cannot be modified.");
        }
        course.UpdateDetails(
            request.Title,
            request.Description,
            timeProvider.GetUtcNow());

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return UpdateCourseDetailsResult.Success(course);

    }
}
