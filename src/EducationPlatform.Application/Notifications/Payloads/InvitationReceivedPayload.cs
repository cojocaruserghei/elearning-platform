namespace EducationPlatform.Application.Notifications.Payloads;

/// <summary><c>InvitationReceived</c> (data-model.md "Payloads"), raised by 008.</summary>
public sealed record InvitationReceivedPayload(
    Guid InvitationId,
    Guid CourseId,
    string CourseTitle,
    string InvitedByName)
{
    public const int InvitedByNameMaxLength = 256;

    public static InvitationReceivedPayload Create(
        Guid invitationId, Guid courseId, string courseTitle, string invitedByName) =>
        new(invitationId, courseId, courseTitle,
            NotificationPayloads.CutRequired(invitedByName, InvitedByNameMaxLength));
}
