namespace EducationPlatform.Application.Identity.UseCases.Commands.UpdateUserRoles;

public enum UpdateUserRolesError
{
    Forbidden,

    /// <summary>005 FR-008.</summary>
    CannotChangeOwnRoles,
    UserNotFound,
    UnknownRole,

    /// <summary>005 FR-009.</summary>
    LastActiveAdmin,
    ConcurrentChange
}
