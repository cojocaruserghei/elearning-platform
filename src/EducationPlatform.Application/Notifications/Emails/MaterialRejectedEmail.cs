using EducationPlatform.Application.Common.Email;

namespace EducationPlatform.Application.Notifications.Emails;

/// <summary>A file the uploader added was found infected and removed (012 US1 AC5).</summary>
public sealed record MaterialRejectedEmail(
    string RecipientName,
    Guid CourseId,
    string CourseTitle,
    string FileName) : IEmailMessage
{
    public static string TemplateName => "MaterialRejected";
}
