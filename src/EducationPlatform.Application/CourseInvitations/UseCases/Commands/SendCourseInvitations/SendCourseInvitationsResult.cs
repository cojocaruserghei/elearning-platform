namespace EducationPlatform.Application.CourseInvitations.UseCases.Commands.SendCourseInvitations;

/// <summary>
/// One row per input recipient, in input order (student IDs first, then emails). <see cref="Link"/> is
/// set only on <see cref="InvitationOutcome.Invited"/> rows and only in this response (research R1).
/// </summary>
public sealed record InvitationRecipientResult(
    Guid? StudentId,
    string? Email,
    InvitationOutcome Outcome,
    Guid? InvitationId,
    string? Link);

public sealed record SendCourseInvitationsResult(
    bool Succeeded,
    IReadOnlyList<InvitationRecipientResult>? Results,
    int Invited,
    int Skipped,
    int RemainingToday,
    SendCourseInvitationsError? Error)
{
    public static SendCourseInvitationsResult Success(
        IReadOnlyList<InvitationRecipientResult> results,
        int remainingToday) =>
        new(
            true,
            results,
            results.Count(row => row.Outcome == InvitationOutcome.Invited),
            results.Count(row => row.Outcome != InvitationOutcome.Invited),
            remainingToday,
            null);

    public static SendCourseInvitationsResult Failure(SendCourseInvitationsError error) =>
        new(false, null, 0, 0, 0, error);

    public static SendCourseInvitationsResult DailyLimit(int remainingToday) =>
        new(false, null, 0, 0, remainingToday, SendCourseInvitationsError.DailyLimitReached);
}
