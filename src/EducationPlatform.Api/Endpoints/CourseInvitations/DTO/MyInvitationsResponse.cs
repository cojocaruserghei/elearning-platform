using EducationPlatform.Application.CourseInvitations.UseCases.Queries.GetMyInvitations;

namespace EducationPlatform.Api.Endpoints.CourseInvitations.DTO;

public sealed record MyInvitationResponse(
    Guid InvitationId,
    Guid CourseId,
    string CourseTitle,
    string TeacherDisplayName,
    DateTimeOffset SentAt);

/// <summary>The body of <c>GET /api/me/invitations</c>.</summary>
public sealed record MyInvitationsResponse(IReadOnlyList<MyInvitationResponse> Items)
{
    public static MyInvitationsResponse From(GetMyInvitationsResult result) =>
        new(result.Items
            .Select(item => new MyInvitationResponse(
                item.InvitationId,
                item.CourseId,
                item.CourseTitle,
                item.TeacherDisplayName,
                item.SentAt))
            .ToList());
}
