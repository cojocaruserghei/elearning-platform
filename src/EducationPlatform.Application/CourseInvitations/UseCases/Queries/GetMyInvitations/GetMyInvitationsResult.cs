namespace EducationPlatform.Application.CourseInvitations.UseCases.Queries.GetMyInvitations;

/// <summary>Spec 008 data-model.md "MyInvitation".</summary>
public sealed record MyInvitation(
    Guid InvitationId,
    Guid CourseId,
    string CourseTitle,
    string TeacherDisplayName,
    DateTimeOffset SentAt);

/// <summary>The contract lists no failures: a non-Student gets an empty list.</summary>
public sealed record GetMyInvitationsResult(IReadOnlyList<MyInvitation> Items)
{
    public static GetMyInvitationsResult Empty { get; } = new([]);
}
