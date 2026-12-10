using EducationPlatform.Application.Common.Email;

namespace EducationPlatform.Application.Notifications.Emails;

/// <summary>027: the recipient is now the course's teacher. Links to the course.</summary>
public sealed record CourseAssignedEmail(
    string RecipientName,
    Guid CourseId,
    string CourseTitle) : IEmailMessage
{
    public static string TemplateName => "CourseAssigned";
}
