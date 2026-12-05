namespace EducationPlatform.Application.Identity.DTO;

/// <summary>One user account with its stored role names.</summary>
public sealed record UserAccount(
    Guid Id,
    string Email,
    string UserName,
    string DisplayName,
    bool EmailConfirmed,
    bool IsActive,
    DateTimeOffset? LockoutEnd,
    IReadOnlyList<string> Roles);
