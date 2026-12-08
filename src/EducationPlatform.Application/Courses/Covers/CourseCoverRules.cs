using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Courses.Covers;

/// <summary>The fixed course cover rules (019 data-model.md "CourseCoverRules").</summary>
public static class CourseCoverRules
{
    /// <summary>data-model.md <c>CourseCoverRules.MaxBytes</c>: the largest upload.</summary>
    public const long MaxBytes = 5 * 1024 * 1024;

    /// <summary>data-model.md <c>CourseCoverRules.MinWidth</c>.</summary>
    public const int MinWidth = CoverCropArea.MinWidth;

    /// <summary>data-model.md <c>CourseCoverRules.MinHeight</c>.</summary>
    public const int MinHeight = CoverCropArea.MinHeight;

    /// <summary>data-model.md <c>CourseCoverRules.MaxPixels</c>: the largest width or height decoded.</summary>
    public const int MaxPixels = 8000;

    /// <summary>data-model.md <c>CourseCoverRules.CardSize</c>.</summary>
    public static (int Width, int Height) CardSize => (640, 360);

    /// <summary>data-model.md <c>CourseCoverRules.BannerSize</c>.</summary>
    public static (int Width, int Height) BannerSize => (1280, 720);

    /// <summary>data-model.md <c>CourseCoverRules.ContentType</c>: every stored cover is WebP.</summary>
    public const string ContentType = "image/webp";
}
