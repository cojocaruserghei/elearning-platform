using EducationPlatform.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace EducationPlatform.Infrastructure.Identity;

/// <summary>
/// The Identity user. The profile columns (spec 014, data-model.md "ApplicationUser") are changed only
/// through <see cref="UserProfileStore"/> and <see cref="IdentityService"/>, which keep their invariants.
/// </summary>
public sealed class ApplicationUser : IdentityUser<Guid>
{
    public bool IsActive { get; set; } = true;

    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Plain text, at most 500 characters.</summary>
    public string? Bio { get; set; }

    /// <summary><c>en</c>, <c>ro</c>, <c>ru</c> or null when the user never chose.</summary>
    public string? PreferredLanguage { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>The current clean, resized avatar.</summary>
    public string? AvatarKey { get; set; }

    /// <summary>The uploaded original that waits for its scan.</summary>
    public string? PendingAvatarKey { get; set; }

    /// <summary>The state of the latest upload; null when the user never uploaded one.</summary>
    public AvatarScanStatus? AvatarScanStatus { get; set; }
}
