using EducationPlatform.Application.CourseInvitations.UseCases.Queries.GetInvitationPreview;

namespace EducationPlatform.Api.Endpoints.CourseInvitations.DTO;

/// <summary>Spec 008 contract "Anonymous endpoint". It never names the recipient.</summary>
public sealed record InvitationPreviewResponse(
    Guid CourseId,
    string CourseTitle,
    string TeacherDisplayName,
    bool IsUsable,
    string Kind)
{
    public static InvitationPreviewResponse From(InvitationPreview preview) =>
        new(preview.CourseId, preview.CourseTitle, preview.TeacherDisplayName, preview.IsUsable, preview.Kind);
}
