using EducationPlatform.Application.Common.Email;

namespace EducationPlatform.Application.Notifications.Emails;

/// <summary>
/// One reply to the student's question, or several combined within 5 minutes (029 contracts/notifications.md
/// "Email"). It never carries what was written (FR-019).
/// </summary>
public sealed record QuestionAnsweredEmail(
    string RecipientName,
    Guid CourseId,
    string CourseTitle,
    Guid QuestionId,
    int Count) : IEmailMessage
{
    public static string TemplateName => "QuestionAnswered";
}
