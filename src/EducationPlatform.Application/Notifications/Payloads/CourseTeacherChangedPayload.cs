namespace EducationPlatform.Application.Notifications.Payloads;

/// <summary>
/// <c>CourseAssigned</c> and <c>CourseUnassigned</c> (027 data-model.md "CourseTeacherChangedPayload"). Not
/// combinable. The title is the course's at the time of the change.
/// </summary>
public sealed record CourseTeacherChangedPayload(
    Guid CourseId,
    string CourseTitle);
