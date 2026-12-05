using EducationPlatform.Application.CourseInvitations.UseCases.Queries.GetCourseInvitations;

namespace EducationPlatform.Api.Endpoints.CourseInvitations.DTO;

public sealed record CourseInvitationItemResponse(
    Guid InvitationId,
    string RecipientKind,
    string? StudentDisplayName,
    string? Email,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? RespondedAt,
    string InvitedByDisplayName);

/// <summary>The body of <c>GET /api/courses/{id}/invitations</c>.</summary>
public sealed record CourseInvitationListResponse(
    IReadOnlyList<CourseInvitationItemResponse> Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    int TotalPages)
{
    public static CourseInvitationListResponse From(GetCourseInvitationsResult result) =>
        new(
            result.Items!
                .Select(item => new CourseInvitationItemResponse(
                    item.InvitationId,
                    item.RecipientKind,
                    item.StudentDisplayName,
                    item.Email,
                    item.Status.ToString(),
                    item.CreatedAt,
                    item.RespondedAt,
                    item.InvitedByDisplayName))
                .ToList(),
            result.TotalCount,
            result.PageNumber,
            result.PageSize,
            result.TotalPages);
}
