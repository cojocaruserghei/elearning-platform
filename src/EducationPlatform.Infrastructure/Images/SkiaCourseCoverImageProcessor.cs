using EducationPlatform.Application.Courses.Covers;
using EducationPlatform.Application.Courses.Covers.Interfaces;
using EducationPlatform.Application.Profiles.Services;
using EducationPlatform.Domain.Entities;
using SkiaSharp;

namespace EducationPlatform.Infrastructure.Images;

/// <summary>
/// Makes a course cover's two sizes with SkiaSharp (019 research R4), as <see cref="SkiaAvatarImageProcessor"/>
/// does for avatars: reads the size from the header and refuses pictures over
/// <see cref="CourseCoverRules.MaxPixels"/> before decoding, applies the EXIF orientation, checks that the
/// crop area fits the upright picture, cuts it and resizes it to <see cref="CourseCoverRules.CardSize"/> and
/// <see cref="CourseCoverRules.BannerSize"/>, then encodes WebP. Re-encoding drops all metadata, EXIF
/// location included, and keeps only the first frame of an animated picture.
/// </summary>
public sealed class SkiaCourseCoverImageProcessor : ICourseCoverImageProcessor
{
    private const int WebpQuality = 82;

    public Task<CourseCoverImageResult> ProcessAsync(
        Stream original,
        AvatarImageKind expected,
        CoverCropArea crop,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(crop);
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Process(original, expected, crop));
    }

    private static CourseCoverImageResult Process(Stream original, AvatarImageKind expected, CoverCropArea crop)
    {
        using var data = SKData.Create(original);
        if (data is null)
        {
            return CourseCoverImageResult.Rejected(CourseCoverImageRejection.Unreadable);
        }

        using var codec = SKCodec.Create(data);
        if (codec is null)
        {
            return CourseCoverImageResult.Rejected(CourseCoverImageRejection.Unreadable);
        }

        if (codec.EncodedFormat != FormatOf(expected))
        {
            return CourseCoverImageResult.Rejected(CourseCoverImageRejection.FormatMismatch);
        }

        var width = codec.Info.Width;
        var height = codec.Info.Height;
        if (width <= 0 || height <= 0)
        {
            return CourseCoverImageResult.Rejected(CourseCoverImageRejection.Unreadable);
        }

        if (width > CourseCoverRules.MaxPixels || height > CourseCoverRules.MaxPixels)
        {
            return CourseCoverImageResult.Rejected(CourseCoverImageRejection.TooLarge);
        }

        var (uprightWidth, uprightHeight) = IsTurned(codec.EncodedOrigin) ? (height, width) : (width, height);
        if ((long)crop.X + crop.Width > uprightWidth || (long)crop.Y + crop.Height > uprightHeight)
        {
            return CourseCoverImageResult.Rejected(CourseCoverImageRejection.CropOutOfBounds);
        }

        var info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var bitmap = new SKBitmap(info);
        var decoded = codec.GetPixels(info, bitmap.GetPixels());
        if (decoded != SKCodecResult.Success)
        {
            return CourseCoverImageResult.Rejected(CourseCoverImageRejection.Unreadable);
        }

        using var image = SKImage.FromBitmap(bitmap);
        var card = Render(image, codec.EncodedOrigin, width, height, crop, CourseCoverRules.CardSize);
        var banner = Render(image, codec.EncodedOrigin, width, height, crop, CourseCoverRules.BannerSize);

        return card is null || banner is null
            ? CourseCoverImageResult.Rejected(CourseCoverImageRejection.Unreadable)
            : CourseCoverImageResult.Success(card, banner);
    }

    private static byte[]? Render(
        SKImage image,
        SKEncodedOrigin origin,
        int width,
        int height,
        CoverCropArea crop,
        (int Width, int Height) size)
    {
        using var surface = SKSurface.Create(
            new SKImageInfo(size.Width, size.Height, SKColorType.Rgba8888, SKAlphaType.Premul));
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.White);
        canvas.SetMatrix(Placement(origin, width, height, crop, size.Width, size.Height));
        canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKCubicResampler.Mitchell));
        canvas.Flush();

        using var snapshot = surface.Snapshot();
        using var webp = snapshot.Encode(SKEncodedImageFormat.Webp, WebpQuality);
        return webp?.ToArray();
    }

    /// <summary>
    /// Maps the stored pixels to the output: first upright per the EXIF origin, then the crop area scaled to
    /// <paramref name="outputWidth"/> × <paramref name="outputHeight"/>.
    /// </summary>
    public static SKMatrix Placement(
        SKEncodedOrigin origin,
        int width,
        int height,
        CoverCropArea crop,
        int outputWidth,
        int outputHeight)
    {
        ArgumentNullException.ThrowIfNull(crop);

        float w = width;
        float h = height;
        var upright = origin switch
        {
            SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1),
            SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightTop => new SKMatrix(0, -1, h, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, h, -1, 0, w, 0, 0, 1),
            SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, w, 0, 0, 1),
            _ => SKMatrix.Identity
        };

        var scaleX = (float)outputWidth / crop.Width;
        var scaleY = (float)outputHeight / crop.Height;
        var cut = SKMatrix.CreateScaleTranslation(scaleX, scaleY, -crop.X * scaleX, -crop.Y * scaleY);

        return SKMatrix.Concat(cut, upright);
    }

    private static bool IsTurned(SKEncodedOrigin origin) =>
        origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;

    private static SKEncodedImageFormat FormatOf(AvatarImageKind kind) => kind switch
    {
        AvatarImageKind.Jpeg => SKEncodedImageFormat.Jpeg,
        AvatarImageKind.Png => SKEncodedImageFormat.Png,
        AvatarImageKind.Webp => SKEncodedImageFormat.Webp,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };
}
