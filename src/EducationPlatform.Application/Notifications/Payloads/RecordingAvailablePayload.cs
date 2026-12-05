namespace EducationPlatform.Application.Notifications.Payloads;

/// <summary><c>RecordingAvailable</c> (data-model.md "Payloads"), raised by 013.</summary>
public sealed record RecordingAvailablePayload(Guid CourseId, string CourseTitle, Guid SessionId, string SessionTitle);
