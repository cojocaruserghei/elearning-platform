using EducationPlatform.Application.Common.Email;

namespace EducationPlatform.Application.Notifications.Emails;

/// <summary>
/// One enrollment, or several combined within 5 minutes (025 research R6). An empty student name is shown
/// as "A student" by the templates.
/// </summary>
public sealed record StudentEnrolledEmail(
    string RecipientName,
    Guid CourseId,
    string CourseTitle,
    int Count,
    string LatestStudentName,
    bool LatestViaInvitation) : IEmailMessage
{
    public static string TemplateName => "StudentEnrolled";
}
