using EducationPlatform.Application.Common.Email;

namespace EducationPlatform.Application.Notifications.Emails;

/// <summary>A session cancelled (US3). Times are UTC.</summary>
public sealed record SessionCancelledEmail(
    string RecipientName,
    Guid CourseId,
    string CourseTitle,
    string SessionTitle,
    string StartsAt,
    string EndsAt,
    string? Reason) : IEmailMessage
{
    public static string TemplateName => "SessionCancelled";
}
