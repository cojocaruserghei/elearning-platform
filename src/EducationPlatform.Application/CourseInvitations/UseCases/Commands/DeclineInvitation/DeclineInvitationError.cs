namespace EducationPlatform.Application.CourseInvitations.UseCases.Commands.DeclineInvitation;

public enum DeclineInvitationError
{
    /// <summary>The caller isn't a Student.</summary>
    Forbidden,

    /// <summary>Unknown, or not the caller's invitation.</summary>
    NotFound,

    /// <summary>Stored as anything but Pending.</summary>
    NotPending,

    /// <summary>Stored as Pending, but its course is no longer open (research R4).</summary>
    NoLongerValid
}
