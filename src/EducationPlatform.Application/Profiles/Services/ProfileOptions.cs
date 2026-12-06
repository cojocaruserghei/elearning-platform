namespace EducationPlatform.Application.Profiles.Services;

/// <summary>
/// The avatar settings, section <c>Profiles</c> (data-model.md "Settings"): <see cref="AvatarMaxBytes"/>,
/// <see cref="AvatarMaxPixels"/>, <see cref="AvatarSize"/>, <see cref="AvatarLinkMinutes"/> and
/// <see cref="PendingRescanAfterMinutes"/>. Infrastructure validates them on start.
/// </summary>
public sealed class ProfileOptions
{
    public const string SectionName = "Profiles";

    /// <summary>data-model.md <c>ProfileOptions.AvatarMaxBytes</c> (FR-006).</summary>
    public long AvatarMaxBytes { get; set; } = 2 * 1024 * 1024;

    /// <summary>data-model.md <c>ProfileOptions.AvatarMaxPixels</c>: the largest width and height decoded.</summary>
    public int AvatarMaxPixels { get; set; } = 4096;

    /// <summary>data-model.md <c>ProfileOptions.AvatarSize</c>: the stored square's side.</summary>
    public int AvatarSize { get; set; } = 256;

    /// <summary>data-model.md <c>ProfileOptions.AvatarLinkMinutes</c>: the signed URL lifetime (research R5).</summary>
    public int AvatarLinkMinutes { get; set; } = 60;

    /// <summary>data-model.md <c>ProfileOptions.PendingRescanAfterMinutes</c>: the sweep threshold (research R3).</summary>
    public int PendingRescanAfterMinutes { get; set; } = 10;
}
