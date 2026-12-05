using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Identity;
using MediatR;

namespace EducationPlatform.Application.CourseInvitations.UseCases.Commands.RevokeCourseInvitation;

public sealed class RevokeCourseInvitationCommandHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    ICourseInvitationRepository invitationRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<RevokeCourseInvitationCommand, RevokeCourseInvitationResult>
{
    public async Task<RevokeCourseInvitationResult> Handle(
        RevokeCourseInvitationCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated ||
            currentUser.UserId is not { } userId ||
            !currentUser.IsInRole(IdentityRules.TeacherRole))
        {
            return RevokeCourseInvitationResult.Failure(RevokeCourseInvitationError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(request.CourseId, cancellationToken);
        if (course is null)
        {
            return RevokeCourseInvitationResult.Failure(RevokeCourseInvitationError.NotFound);
        }

        if (course.TeacherId != userId)
        {
            return RevokeCourseInvitationResult.Failure(RevokeCourseInvitationError.Forbidden);
        }

        var found = await invitationRepository.GetByIdAsync(request.InvitationId, cancellationToken);
        if (found is null || found.Invitation.CourseId != course.Id)
        {
            return RevokeCourseInvitationResult.Failure(RevokeCourseInvitationError.NotFound);
        }

        if (!found.Invitation.IsPending)
        {
            return RevokeCourseInvitationResult.Failure(RevokeCourseInvitationError.NotPending);
        }

        found.Invitation.Revoke(timeProvider.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return RevokeCourseInvitationResult.Success();
    }
}
