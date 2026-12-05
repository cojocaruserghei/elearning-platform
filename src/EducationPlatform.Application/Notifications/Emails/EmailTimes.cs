using System.Globalization;

namespace EducationPlatform.Application.Notifications.Emails;

/// <summary>Times in notification emails: UTC, labeled in the template, until 014 adds time zones (research R14).</summary>
public static class EmailTimes
{
    public static string DateTime(DateTimeOffset value) =>
        value.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    public static string Time(DateTimeOffset value) =>
        value.UtcDateTime.ToString("HH:mm", CultureInfo.InvariantCulture);

    /// <summary>The end time alone when it's on the start's UTC day, else the full date and time.</summary>
    public static string End(DateTimeOffset startsAt, DateTimeOffset endsAt) =>
        startsAt.UtcDateTime.Date == endsAt.UtcDateTime.Date ? Time(endsAt) : DateTime(endsAt);
}
