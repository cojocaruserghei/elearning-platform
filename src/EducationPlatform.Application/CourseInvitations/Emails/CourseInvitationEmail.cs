using EducationPlatform.Application.Common.Email;

namespace EducationPlatform.Application.CourseInvitations.Emails;

/// <summary>
/// An invitation to a course (spec 008 FR-010). Always sent, whatever the recipient's email choice.
/// <see cref="InvitationPath"/> is <c>/catalog/{courseId}?invitation={token}</c>: the plain token lives
/// only in this queued model until 009 sends the email (spec FR-007). <see cref="RecipientName"/> is
/// null for an address without an account.
/// </summary>
public sealed record CourseInvitationEmail(
    string? RecipientName,
    string CourseTitle,
    string TeacherName,
    string InvitationPath) : IEmailMessage
{
    public static string TemplateName => "CourseInvitation";
}
