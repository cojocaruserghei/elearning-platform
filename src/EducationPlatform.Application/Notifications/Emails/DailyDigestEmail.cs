using EducationPlatform.Application.Common.Email;

namespace EducationPlatform.Application.Notifications.Emails;

/// <summary>The morning digest (US2, research R14). Times are <c>HH:mm</c>, UTC.</summary>
public sealed record DailyDigestEmail(
    string RecipientName,
    string Date,
    IReadOnlyList<DigestEmailItem> Teaching,
    IReadOnlyList<DigestEmailItem> Attending) : IEmailMessage
{
    public static string TemplateName => "DailyDigest";
}

public sealed record DigestEmailItem(
    Guid CourseId,
    string CourseTitle,
    string SessionTitle,
    string StartsAt,
    string EndsAt);
