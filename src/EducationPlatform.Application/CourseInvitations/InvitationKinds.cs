using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.CourseInvitations;

/// <summary>The contract's names for an invitation's target: <c>student</c> or <c>email</c>.</summary>
public static class InvitationKinds
{
    public const string Student = "student";
    public const string Email = "email";

    public static string Of(CourseInvitation invitation) =>
        invitation.StudentId is not null ? Student : Email;
}
