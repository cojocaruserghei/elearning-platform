using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Commands.UnpublishCourse;

public sealed class UnpublishCourseCommandHandler(
    IUnitOfWork unitOfWork,
    ICourseRepository courseRepository,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ICourseInvitationRepository invitationRepository)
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

        var now = timeProvider.GetUtcNow();

        course.Unpublish(now);

        // 008 research R5: Pending invitations are revoked in the same save and stay revoked.
        foreach (var invitation in await invitationRepository.GetPendingByCourseForUpdateAsync(
                     course.Id,
                     cancellationToken))
        {
            invitation.Revoke(now);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return UnpublishCourseResult.Success(course);
    }
}
