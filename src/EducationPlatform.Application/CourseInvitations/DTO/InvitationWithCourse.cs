using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.CourseInvitations.DTO;

/// <summary>An invitation with what <see cref="InvitationValidity"/> needs about its course.</summary>
public sealed record InvitationWithCourse(
    CourseInvitation Invitation,
    string CourseTitle,
    CourseStatus CourseStatus,
    bool CourseHasStartedSession)
{
    public bool IsUsable =>
        InvitationValidity.IsUsable(Invitation.Status, CourseStatus, CourseHasStartedSession);
}
