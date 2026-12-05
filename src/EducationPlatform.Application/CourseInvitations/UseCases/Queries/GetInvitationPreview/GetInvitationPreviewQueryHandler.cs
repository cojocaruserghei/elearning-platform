using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using MediatR;

namespace EducationPlatform.Application.CourseInvitations.UseCases.Queries.GetInvitationPreview;

public sealed class GetInvitationPreviewQueryHandler(
    ICourseInvitationRepository invitationRepository,
    IUserProfileRepository userProfiles)
    : IRequestHandler<GetInvitationPreviewQuery, GetInvitationPreviewResult>
{
    public async Task<GetInvitationPreviewResult> Handle(
        GetInvitationPreviewQuery request,
        CancellationToken cancellationToken)
    {
        // Research R2: a malformed token never reaches the database.
        if (!InvitationTokens.IsWellFormed(request.Token))
        {
            return GetInvitationPreviewResult.Failure(GetInvitationPreviewError.NotFound);
        }

        var found = await invitationRepository.GetByTokenHashAsync(
            InvitationTokens.Hash(request.Token),
            cancellationToken);

        if (found is null)
        {
            return GetInvitationPreviewResult.Failure(GetInvitationPreviewError.NotFound);
        }

        var teacherName = await userProfiles.GetDisplayNameAsync(
            found.Invitation.InvitedByTeacherId,
            cancellationToken);

        return GetInvitationPreviewResult.Success(new InvitationPreview(
            found.Invitation.CourseId,
            found.CourseTitle,
            teacherName ?? string.Empty,
            found.IsUsable,
            InvitationKinds.Of(found.Invitation)));
    }
}
