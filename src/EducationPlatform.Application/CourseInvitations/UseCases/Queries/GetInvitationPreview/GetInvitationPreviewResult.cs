namespace EducationPlatform.Application.CourseInvitations.UseCases.Queries.GetInvitationPreview;

/// <summary>
/// Spec 008 data-model.md "InvitationPreview". It never names the recipient or the invitation.
/// <see cref="Kind"/> is <c>student</c> or <c>email</c>.
/// </summary>
public sealed record InvitationPreview(
    Guid CourseId,
    string CourseTitle,
    string TeacherDisplayName,
    bool IsUsable,
    string Kind);

public sealed record GetInvitationPreviewResult(
    InvitationPreview? Preview,
    GetInvitationPreviewError? Error)
{
    public bool Succeeded => Preview is not null;

    public static GetInvitationPreviewResult Success(InvitationPreview preview) => new(preview, null);

    public static GetInvitationPreviewResult Failure(GetInvitationPreviewError error) => new(null, error);
}
