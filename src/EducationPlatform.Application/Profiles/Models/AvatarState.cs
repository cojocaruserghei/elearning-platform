using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Profiles.Models;

/// <summary>A user's avatar columns (data-model.md "ApplicationUser").</summary>
public sealed record AvatarState(
    Guid UserId,
    string? AvatarKey,
    string? PendingAvatarKey,
    AvatarScanStatus? Status);
