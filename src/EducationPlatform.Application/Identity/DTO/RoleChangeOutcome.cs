namespace EducationPlatform.Application.Identity.DTO;

public enum RoleChangeOutcome
{
    Updated,
    UserNotFound,
    UnknownRole,

    /// <summary>The change would leave no active administrator (005 FR-009).</summary>
    LastActiveAdmin,

    /// <summary>Another request changed roles or status at the same time; nothing was saved.</summary>
    ConcurrentChange
}
