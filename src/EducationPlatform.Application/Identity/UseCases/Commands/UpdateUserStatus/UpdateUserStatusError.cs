namespace EducationPlatform.Application.Identity.UseCases.Commands.UpdateUserStatus;

public enum UpdateUserStatusError
{
    Forbidden,

    /// <summary>005 FR-008.</summary>
    CannotDeactivateSelf,
    UserNotFound,

    /// <summary>005 FR-009.</summary>
    LastActiveAdmin,
    ConcurrentChange
}
