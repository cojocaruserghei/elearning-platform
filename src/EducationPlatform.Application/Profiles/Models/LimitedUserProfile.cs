namespace EducationPlatform.Application.Profiles.Models;

/// <summary>
/// The profile a linked teacher sees (research R6). It has no email, language, date, role or status on
/// purpose, so no teacher response can carry them (SC-001).
/// </summary>
public sealed record LimitedUserProfile(
    Guid Id,
    string DisplayName,
    string? AvatarKey,
    string? Bio);
