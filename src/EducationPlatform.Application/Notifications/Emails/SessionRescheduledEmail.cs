using EducationPlatform.Application.Common.Email;

namespace EducationPlatform.Application.Notifications.Emails;

/// <summary>A session moved (US3). Times are UTC.</summary>
public sealed record SessionRescheduledEmail(
    string RecipientName,
    Guid CourseId,
    string CourseTitle,
    string SessionTitle,
    string StartsAt,
    string EndsAt,
    string PreviousStartsAt,
    string? Reason) : IEmailMessage
{
    public static string TemplateName => "SessionRescheduled";
}
