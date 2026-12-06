namespace EducationPlatform.Application.Notifications.Payloads;

/// <summary>
/// <c>RecordingAvailable</c> (data-model.md "Payloads"), raised by 013 when a recording becomes Ready.
/// <see cref="RecordingId"/> lets the frontend open the player (013 research R11).
/// </summary>
public sealed record RecordingAvailablePayload(
    Guid CourseId,
    string CourseTitle,
    Guid SessionId,
    string SessionTitle,
    Guid RecordingId);
