namespace EducationPlatform.Application.Identity.DTO;

/// <summary>
/// One user account with its stored role names. <see cref="AvatarKey"/>, <see cref="CreatedAt"/> and
/// <see cref="PreferredLanguage"/> come from 014.
/// </summary>
public sealed record UserAccount(
    Guid Id,
    string Email,
    string UserName,
    string DisplayName,
    bool EmailConfirmed,
    bool IsActive,
    DateTimeOffset? LockoutEnd,
    IReadOnlyList<string> Roles,
    string? AvatarKey = null,
    DateTimeOffset CreatedAt = default,
    string? PreferredLanguage = null);
