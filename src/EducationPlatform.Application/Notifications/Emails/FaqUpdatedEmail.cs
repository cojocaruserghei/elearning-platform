using EducationPlatform.Application.Common.Email;

namespace EducationPlatform.Application.Notifications.Emails;

/// <summary>An FAQ entry was added or edited (012 US4).</summary>
public sealed record FaqUpdatedEmail(
    string RecipientName,
    Guid CourseId,
    string CourseTitle,
    string Question) : IEmailMessage
{
    public static string TemplateName => "FaqUpdated";
}
