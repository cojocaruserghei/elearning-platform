using EducationPlatform.Application.Profiles.Services;
using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Courses.Covers.Interfaces;

/// <summary>
/// Decodes a scanned cover, applies its orientation, cuts <paramref name="crop"/> and writes the card and
/// banner WebP files (019 research R4). Never called on an unscanned file.
/// </summary>
public interface ICourseCoverImageProcessor
{
    Task<CourseCoverImageResult> ProcessAsync(
        Stream original,
        AvatarImageKind expected,
        CoverCropArea crop,
        CancellationToken cancellationToken);
}

/// <summary>Why a cover was refused. Shown to the user only as "This file was rejected".</summary>
public enum CourseCoverImageRejection
{
    Unreadable,
    FormatMismatch,
    TooLarge,
    CropOutOfBounds
}

/// <summary>Either both WebP sizes or the reason the picture was refused.</summary>
public sealed record CourseCoverImageResult(byte[]? Card, byte[]? Banner, CourseCoverImageRejection? Rejection)
{
    public bool Succeeded => Card is not null && Banner is not null;

    public static CourseCoverImageResult Success(byte[] card, byte[] banner) => new(card, banner, null);

    public static CourseCoverImageResult Rejected(CourseCoverImageRejection rejection) => new(null, null, rejection);
}
