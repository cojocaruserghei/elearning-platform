using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Commands.UnpublishCourse;

public sealed class UnpublishCourseCommandHandler(
    IUnitOfWork unitOfWork,
    ICourseRepository courseRepository,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<UnpublishCourseCommand, UnpublishCourseResult>
{
    public async Task<UnpublishCourseResult> Handle(
        UnpublishCourseCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return UnpublishCourseResult.Failure(
                UnpublishCourseError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (course is null)
        {
            return UnpublishCourseResult.Failure(
                UnpublishCourseError.NotFound);
        }

        var isAdmin = currentUser.IsInRole("Admin");

        var isOwnerTeacher =
            currentUser.IsInRole("Teacher") &&
            course.TeacherId == currentUser.UserId.Value;

        if (!isAdmin && !isOwnerTeacher)
        {
            return UnpublishCourseResult.Failure(
                UnpublishCourseError.Forbidden);
        }

        if (course.Status != CourseStatus.Published)
        {
            return UnpublishCourseResult.Failure(
                UnpublishCourseError.InvalidStatus);
        }

        course.Unpublish(timeProvider.GetUtcNow());

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return UnpublishCourseResult.Success(course);
    }
}
