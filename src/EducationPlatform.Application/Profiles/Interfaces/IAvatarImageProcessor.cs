using EducationPlatform.Application.Profiles.Services;

namespace EducationPlatform.Application.Profiles.Interfaces;

/// <summary>
/// Decodes a scanned avatar and re-encodes it as a square WebP of <c>ProfileOptions.AvatarSize</c>
/// (research R3, R4). Never called on an unscanned file.
/// </summary>
public interface IAvatarImageProcessor
{
    Task<AvatarImageResult> ProcessAsync(
        Stream original,
        AvatarImageKind expected,
        CancellationToken cancellationToken);
}

/// <summary>Why an image was refused. Shown to the user only as "This file was rejected".</summary>
public enum AvatarImageRejection
{
    Unreadable,
    FormatMismatch,
    TooLarge
}

/// <summary>Either the WebP bytes or the reason the image was refused.</summary>
public sealed record AvatarImageResult(byte[]? Webp, AvatarImageRejection? Rejection)
{
    public static AvatarImageResult Success(byte[] webp) => new(webp, null);

    public static AvatarImageResult Rejected(AvatarImageRejection rejection) => new(null, rejection);
}
