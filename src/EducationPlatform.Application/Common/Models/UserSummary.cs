namespace EducationPlatform.Application.Common.Models;

/// <summary>A user's display name and whether their account is active (027 research R7).</summary>
public sealed record UserSummary(
    string? DisplayName,
    bool IsActive);
