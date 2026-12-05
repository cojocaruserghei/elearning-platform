using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.CourseInvitations.UseCases.Queries.GetCourseInvitations;

/// <summary>
/// Spec 008 data-model.md "CourseInvitationListItem". <see cref="Email"/> is set only on email rows, and
/// <see cref="Status"/> is the shown status.
/// </summary>
public sealed record CourseInvitationListItem(
    Guid InvitationId,
    string RecipientKind,
    string? StudentDisplayName,
    string? Email,
    InvitationStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? RespondedAt,
    string InvitedByDisplayName);

public sealed record GetCourseInvitationsResult(
    bool Succeeded,
    IReadOnlyList<CourseInvitationListItem>? Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    GetCourseInvitationsError? Error)
{
    public int TotalPages =>
        PageSize > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 0;

    public static GetCourseInvitationsResult Success(
        IReadOnlyList<CourseInvitationListItem> items,
        int totalCount,
        int pageNumber,
        int pageSize) =>
        new(true, items, totalCount, pageNumber, pageSize, null);

    public static GetCourseInvitationsResult Failure(GetCourseInvitationsError error) =>
        new(false, null, 0, 0, 0, error);
}
