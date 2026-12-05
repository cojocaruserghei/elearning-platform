using EducationPlatform.Application.CourseInvitations.UseCases.Commands.SendCourseInvitations;

namespace EducationPlatform.Api.Endpoints.CourseInvitations.DTO;

public sealed record InvitationRecipientResponse(
    Guid? StudentId,
    string? Email,
    string Outcome,
    Guid? InvitationId,
    string? Link)
{
    public static InvitationRecipientResponse From(InvitationRecipientResult row) =>
        new(row.StudentId, row.Email, OutcomeName(row.Outcome), row.InvitationId, row.Link);

    /// <summary>The contract's camelCase outcome names (FR-004).</summary>
    public static string OutcomeName(InvitationOutcome outcome) => outcome switch
    {
        InvitationOutcome.Invited => "invited",
        InvitationOutcome.AlreadyEnrolled => "alreadyEnrolled",
        InvitationOutcome.AlreadyInvited => "alreadyInvited",
        InvitationOutcome.Declined => "declined",
        InvitationOutcome.InvalidEmail => "invalidEmail",
        InvitationOutcome.NotAStudent => "notAStudent",
        _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, null)
    };
}

public sealed record SendCourseInvitationsResponse(
    IReadOnlyList<InvitationRecipientResponse> Results,
    int Invited,
    int Skipped,
    int RemainingToday)
{
    public static SendCourseInvitationsResponse From(SendCourseInvitationsResult result) =>
        new(
            result.Results!.Select(InvitationRecipientResponse.From).ToArray(),
            result.Invited,
            result.Skipped,
            result.RemainingToday);
}
