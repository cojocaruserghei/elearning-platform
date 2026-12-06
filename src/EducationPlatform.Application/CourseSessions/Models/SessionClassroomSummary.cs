namespace EducationPlatform.Application.CourseSessions.Models;

/// <summary>
/// The classroom of a started session, open or closed, and whether its chat has a message (017
/// data-model.md "Course session list item": <c>ClassroomId</c> and <c>HasChat</c>).
/// </summary>
public sealed record SessionClassroomSummary(
    Guid SessionId,
    Guid ClassroomId,
    bool HasChat);
