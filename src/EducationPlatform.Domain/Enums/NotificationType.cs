namespace EducationPlatform.Domain.Enums;

/// <summary>
/// The kinds of in-app notification (spec 011 data-model.md). The numbers are stored: never renumber.
/// Types 5–9 are raised by later features (012, 013, 008).
/// </summary>
public enum NotificationType
{
    DailyDigest = 1,
    SessionScheduled = 2,
    SessionRescheduled = 3,
    SessionCancelled = 4,
    MaterialAdded = 5,
    FaqUpdated = 6,
    MaterialRejected = 7,
    RecordingAvailable = 8,
    InvitationReceived = 9
}
