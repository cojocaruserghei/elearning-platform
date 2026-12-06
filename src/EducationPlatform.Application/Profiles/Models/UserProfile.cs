using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Profiles.Models;

/// <summary>The full profile: for the user themself and for Admins (data-model.md "Read models").</summary>
public sealed record UserProfile(
    Guid Id,
    string DisplayName,
    string Email,
    string? AvatarKey,
    AvatarScanStatus? AvatarStatus,
    string? Bio,
    string? PreferredLanguage,
    DateTimeOffset CreatedAt,
    IReadOnlyList<string> Roles,
    bool IsActive);
