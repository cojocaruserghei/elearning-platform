using EducationPlatform.Application.Common.Email;

namespace EducationPlatform.Application.Notifications.Emails;

/// <summary>A new session in a course the student attends (US3). Times are UTC.</summary>
public sealed record SessionScheduledEmail(
    string RecipientName,
    Guid CourseId,
    string CourseTitle,
    string SessionTitle,
    string StartsAt,
    string EndsAt,
    string? Description) : IEmailMessage
{
    public static string TemplateName => "SessionScheduled";
}
