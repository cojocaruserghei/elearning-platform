using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.Identity;
using EducationPlatform.Application.Identity.Interfaces;
using MediatR;

namespace EducationPlatform.Application.CourseInvitations.UseCases.Commands.DeclineInvitation;

public sealed class DeclineInvitationCommandHandler(
    ICurrentUser currentUser,
    IIdentityService identityService,
    ICourseInvitationRepository invitationRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<DeclineInvitationCommand, DeclineInvitationResult>
{
    public async Task<DeclineInvitationResult> Handle(
        DeclineInvitationCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated ||
            currentUser.UserId is not { } userId ||
            !currentUser.IsInRole(IdentityRules.StudentRole))
        {
            return DeclineInvitationResult.Failure(DeclineInvitationError.Forbidden);
        }

        var found = await invitationRepository.GetByIdAsync(request.InvitationId, cancellationToken);
        if (found is null)
        {
            return DeclineInvitationResult.Failure(DeclineInvitationError.NotFound);
        }

        // Someone else's invitation looks the same as an unknown one.
        var account = await identityService.FindByIdAsync(userId, cancellationToken);
        var email = account is null ? null : InvitationEmails.Normalize(account.Email);
        if (!found.Invitation.IsFor(userId, email))
        {
            return DeclineInvitationResult.Failure(DeclineInvitationError.NotFound);
        }

        if (!found.Invitation.IsPending)
        {
            return DeclineInvitationResult.Failure(DeclineInvitationError.NotPending);
        }

        if (!found.IsUsable)
        {
            return DeclineInvitationResult.Failure(DeclineInvitationError.NoLongerValid);
        }

        found.Invitation.Decline(timeProvider.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return DeclineInvitationResult.Success();
    }
}
