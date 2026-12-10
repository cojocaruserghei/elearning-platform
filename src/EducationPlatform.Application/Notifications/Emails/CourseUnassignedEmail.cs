using EducationPlatform.Application.Common.Email;

namespace EducationPlatform.Application.Notifications.Emails;

/// <summary>027: the recipient's course was moved to another teacher. No course link: they lost access.</summary>
public sealed record CourseUnassignedEmail(
    string RecipientName,
    Guid CourseId,
    string CourseTitle) : IEmailMessage
{
    public static string TemplateName => "CourseUnassigned";
}
