using EducationPlatform.Application.Common.Email;

namespace EducationPlatform.Application.Notifications.Emails;

/// <summary>
/// One message from a student, or several combined within 5 minutes (029 contracts/notifications.md "Email").
/// An empty student name is shown as "A student" by the templates. It never carries what was written (FR-019).
/// </summary>
public sealed record StudentQuestionEmail(
    string RecipientName,
    Guid CourseId,
    string CourseTitle,
    int Count,
    string LatestStudentName,
    bool LatestIsFollowUp,
    Guid LatestQuestionId) : IEmailMessage
{
    public static string TemplateName => "StudentQuestion";
}
