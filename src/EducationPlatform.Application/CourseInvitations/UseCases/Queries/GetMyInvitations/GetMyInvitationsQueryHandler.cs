using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.Identity;
using EducationPlatform.Application.Identity.Interfaces;
using MediatR;

namespace EducationPlatform.Application.CourseInvitations.UseCases.Queries.GetMyInvitations;

public sealed class GetMyInvitationsQueryHandler(
    ICurrentUser currentUser,
    IIdentityService identityService,
    ICourseInvitationRepository invitationRepository,
    IUserProfileRepository userProfiles)
    : IRequestHandler<GetMyInvitationsQuery, GetMyInvitationsResult>
{
    public async Task<GetMyInvitationsResult> Handle(
        GetMyInvitationsQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated ||
            currentUser.UserId is not { } userId ||
            !currentUser.IsInRole(IdentityRules.StudentRole))
        {
            return GetMyInvitationsResult.Empty;
        }

        // Email invitations match the account's address (research R12).
        var account = await identityService.FindByIdAsync(userId, cancellationToken);
        var email = account is null ? null : InvitationEmails.Normalize(account.Email);

        var pending = await invitationRepository.ListPendingForUserAsync(
            userId,
            email,
            InvitationRules.MaxMyInvitations,
            cancellationToken);

        var usable = pending.Where(item => item.IsUsable).ToList();
        if (usable.Count == 0)
        {
            return GetMyInvitationsResult.Empty;
        }

        var teacherNames = await userProfiles.GetDisplayNamesAsync(
            usable.Select(item => item.Invitation.InvitedByTeacherId).Distinct().ToList(),
            cancellationToken);

        return new GetMyInvitationsResult(usable
            .Select(item => new MyInvitation(
                item.Invitation.Id,
                item.Invitation.CourseId,
                item.CourseTitle,
                teacherNames.GetValueOrDefault(item.Invitation.InvitedByTeacherId) ?? string.Empty,
                item.Invitation.CreatedAt))
            .ToList());
    }
}
