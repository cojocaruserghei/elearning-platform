using EducationPlatform.Application.Common.Email;

namespace EducationPlatform.Application.Notifications.Emails;

/// <summary>A clean material, or several combined within 5 minutes (012 research R7). Count is the number of files.</summary>
public sealed record MaterialAddedEmail(
    string RecipientName,
    Guid CourseId,
    string CourseTitle,
    int Count,
    string LatestTitle) : IEmailMessage
{
    public static string TemplateName => "MaterialAdded";
}
