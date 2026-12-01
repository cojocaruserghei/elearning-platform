using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Commands.ArchiveCourse;

public sealed class ArchiveCourseCommandHandler(
    IUnitOfWork unitOfWork,
    ICourseRepository courseRepository,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<ArchiveCourseCommand, ArchiveCourseResult>
{
    public async Task<ArchiveCourseResult> Handle(
        ArchiveCourseCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return ArchiveCourseResult.Failure(
                ArchiveCourseError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (course is null)
        {
            return ArchiveCourseResult.Failure(
                ArchiveCourseError.NotFound);
        }

        var isAdmin = currentUser.IsInRole("Admin");

        var isOwnerTeacher =
            currentUser.IsInRole("Teacher") &&
            course.TeacherId == currentUser.UserId.Value;

        if (!isAdmin && !isOwnerTeacher)
        {
            return ArchiveCourseResult.Failure(
                ArchiveCourseError.Forbidden);
        }

        if (course.Status == CourseStatus.Archived)
        {
            return ArchiveCourseResult.Failure(
                ArchiveCourseError.InvalidStatus);
        }

        course.Archive(timeProvider.GetUtcNow());

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ArchiveCourseResult.Success(course);
    }
}
