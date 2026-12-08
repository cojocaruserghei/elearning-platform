using EducationPlatform.Application.Profiles.Services;

namespace EducationPlatform.Application.Courses.Covers;

/// <summary>
/// The magic-byte image check covers share with avatars (019 research R1): JPEG, PNG or WebP by content.
/// It wraps <see cref="AvatarImageType"/>, so both features accept the same formats.
/// </summary>
public static class CoverImageType
{
    /// <summary>The format given by the first bytes, or null. The stream must be seekable; it is left at 0.</summary>
    public static AvatarImageKind? Sniff(Stream content) => AvatarImageType.Sniff(content);

    public static string ContentTypeOf(AvatarImageKind kind) => AvatarImageType.ContentTypeOf(kind);
}
