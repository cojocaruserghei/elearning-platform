namespace EducationPlatform.Application.CourseInvitations;

/// <summary>The limits of spec 008 (data-model.md "Constants").</summary>
public static class InvitationRules
{
    /// <summary>FR-013: student IDs plus emails in one send, before duplicates are removed.</summary>
    public const int MaxRecipientsPerRequest = 50;

    /// <summary>FR-013, research R7: new invitations per course per UTC day.</summary>
    public const int MaxNewInvitationsPerCoursePerDay = 200;

    /// <summary>Matches the Identity email column.</summary>
    public const int MaxEmailLength = 256;

    /// <summary>The longest entry accepted in a send request, before trimming (data-model.md).</summary>
    public const int MaxRawEmailLength = 320;

    /// <summary>FR-014.</summary>
    public const int MinStudentSearchLength = 3;

    public const int MaxStudentSearchLength = 256;

    /// <summary>Research R9.</summary>
    public const int MaxStudentSearchPageSize = 50;

    /// <summary>Research R12.</summary>
    public const int MaxMyInvitations = 50;

    /// <summary>The owner list (data-model.md "CourseInvitationListItem").</summary>
    public const int MaxListPageSize = 100;

    /// <summary>The path the invitation link opens, without the frontend's origin (research R1).</summary>
    public static string LinkPath(Guid courseId, string token) =>
        $"/catalog/{courseId}?invitation={token}";
}
