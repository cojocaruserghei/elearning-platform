using EducationPlatform.Application.Profiles.Interfaces;
using EducationPlatform.Application.Profiles.Services;
using SkiaSharp;

namespace EducationPlatform.Infrastructure.Images;

/// <summary>
/// Makes the avatar with SkiaSharp (014 research R4): reads the size from the header and refuses images
/// over <see cref="ProfileOptions.AvatarMaxPixels"/> before decoding, applies the EXIF orientation, crops
/// the center square and resizes it to <see cref="ProfileOptions.AvatarSize"/>, then encodes a WebP.
/// Re-encoding drops all metadata, EXIF location included.
/// </summary>
public sealed class SkiaAvatarImageProcessor(ProfileOptions options) : IAvatarImageProcessor
{
    private const int WebpQuality = 85;

    public Task<AvatarImageResult> ProcessAsync(
        Stream original,
        AvatarImageKind expected,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Process(original, expected));
    }

    private AvatarImageResult Process(Stream original, AvatarImageKind expected)
    {
        using var data = SKData.Create(original);
        if (data is null)
        {
            return AvatarImageResult.Rejected(AvatarImageRejection.Unreadable);
        }

        using var codec = SKCodec.Create(data);
        if (codec is null)
        {
            return AvatarImageResult.Rejected(AvatarImageRejection.Unreadable);
        }

        if (codec.EncodedFormat != FormatOf(expected))
        {
            return AvatarImageResult.Rejected(AvatarImageRejection.FormatMismatch);
        }

        var width = codec.Info.Width;
        var height = codec.Info.Height;
        if (width <= 0 || height <= 0)
        {
            return AvatarImageResult.Rejected(AvatarImageRejection.Unreadable);
        }

        if (width > options.AvatarMaxPixels || height > options.AvatarMaxPixels)
        {
            return AvatarImageResult.Rejected(AvatarImageRejection.TooLarge);
        }

        var info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var bitmap = new SKBitmap(info);
        var decoded = codec.GetPixels(info, bitmap.GetPixels());
        if (decoded != SKCodecResult.Success)
        {
            return AvatarImageResult.Rejected(AvatarImageRejection.Unreadable);
        }

        using var image = SKImage.FromBitmap(bitmap);
        var size = options.AvatarSize;
        using var surface = SKSurface.Create(new SKImageInfo(size, size, SKColorType.Rgba8888, SKAlphaType.Premul));
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.Transparent);
        canvas.SetMatrix(Placement(codec.EncodedOrigin, width, height, size));
        canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        canvas.Flush();

        using var result = surface.Snapshot();
        using var webp = result.Encode(SKEncodedImageFormat.Webp, WebpQuality);
        return webp is null
            ? AvatarImageResult.Rejected(AvatarImageRejection.Unreadable)
            : AvatarImageResult.Success(webp.ToArray());
    }

    /// <summary>
    /// Maps the stored pixels to the output: first upright per the EXIF origin, then the center square scaled
    /// to <paramref name="size"/>.
    /// </summary>
    public static SKMatrix Placement(SKEncodedOrigin origin, int width, int height, int size)
    {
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

        var turned = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var uprightWidth = turned ? h : w;
        var uprightHeight = turned ? w : h;
        var side = Math.Min(uprightWidth, uprightHeight);
        var scale = size / side;

        var crop = SKMatrix.CreateScaleTranslation(
            scale,
            scale,
            -(uprightWidth - side) / 2 * scale,
            -(uprightHeight - side) / 2 * scale);

        return SKMatrix.Concat(crop, upright);
    }

    private static SKEncodedImageFormat FormatOf(AvatarImageKind kind) => kind switch
    {
        AvatarImageKind.Jpeg => SKEncodedImageFormat.Jpeg,
        AvatarImageKind.Png => SKEncodedImageFormat.Png,
        AvatarImageKind.Webp => SKEncodedImageFormat.Webp,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };
}
