using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Commands.DeleteCourse;

/// <summary>
/// Hard-deletes a Draft course with no sessions and no enrollments (FR-014a). Anything else must
/// be archived instead.
/// </summary>
public sealed class DeleteCourseCommandHandler(
    IUnitOfWork unitOfWork,
    ICourseRepository courseRepository,
    ICurrentUser currentUser)
    : IRequestHandler<DeleteCourseCommand, DeleteCourseResult>
{
    public async Task<DeleteCourseResult> Handle(
        DeleteCourseCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return DeleteCourseResult.Failure(
                DeleteCourseError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (course is null)
        {
            return DeleteCourseResult.Failure(
                DeleteCourseError.NotFound);
        }

        var isAdmin = currentUser.IsInRole("Admin");

        var isOwnerTeacher =
            currentUser.IsInRole("Teacher") &&
            course.TeacherId == currentUser.UserId.Value;

        if (!isAdmin && !isOwnerTeacher)
        {
            return DeleteCourseResult.Failure(
                DeleteCourseError.Forbidden);
        }

        if (course.Status != CourseStatus.Draft)
        {
            return DeleteCourseResult.Failure(
                DeleteCourseError.InvalidStatus);
        }

        if (await courseRepository.HasContentAsync(course.Id, cancellationToken))
        {
            return DeleteCourseResult.Failure(
                DeleteCourseError.HasContent);
        }

        course.EnsureCanBeDeleted();
        courseRepository.Remove(course);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return DeleteCourseResult.Success();
    }
}
