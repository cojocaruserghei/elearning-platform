using EducationPlatform.Application.Courses.Covers.Interfaces;
using EducationPlatform.Application.Profiles.Services;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Infrastructure.Images;
using SkiaSharp;

namespace EducationPlatform.UnitTests.Infrastructure.Images;

/// <summary>019 research R4, with pictures drawn in the test.</summary>
public sealed class SkiaCourseCoverImageProcessorTests
{
    private static readonly CoverCropArea Full = CoverCropArea.Create(0, 0, 1280, 720);

    private readonly SkiaCourseCoverImageProcessor processor = new();

    [Theory]
    [InlineData(SKEncodedImageFormat.Jpeg, AvatarImageKind.Jpeg)]
    [InlineData(SKEncodedImageFormat.Png, AvatarImageKind.Png)]
    [InlineData(SKEncodedImageFormat.Webp, AvatarImageKind.Webp)]
    public async Task EachFormat_GivesACardAndABannerOfExactSize(SKEncodedImageFormat format, AvatarImageKind kind)
    {
        var result = await Process(Stripes(1280, 720, format, SKColors.Green), kind, Full);

        using var card = Decode(result.Card);
        using var banner = Decode(result.Banner);
        Assert.Equal(SKEncodedImageFormat.Webp, card.Format);
        Assert.Equal((640, 360), (card.Bitmap.Width, card.Bitmap.Height));
        Assert.Equal(SKEncodedImageFormat.Webp, banner.Format);
        Assert.Equal((1280, 720), (banner.Bitmap.Width, banner.Bitmap.Height));
    }

    [Fact]
    public async Task TheCropAreaIsHonoured()
    {
        // Quadrants: red, lime / blue, yellow. The area is the bottom-right one.
        var png = Quadrants(1280, 720, SKColors.Red, SKColors.Lime, SKColors.Blue, SKColors.Yellow);

        var result = await Process(png, AvatarImageKind.Png, CoverCropArea.Create(640, 360, 640, 360));

        using var card = Decode(result.Card);
        AssertNear(SKColors.Yellow, card.Bitmap.GetPixel(10, 10));
        AssertNear(SKColors.Yellow, card.Bitmap.GetPixel(630, 350));
    }

    [Fact]
    public async Task ExifOrientation6_IsAppliedBeforeCropping()
    {
        // Stored 720×1280: red left, blue right. Orientation 6 turns it 90° clockwise: red on top.
        var jpeg = WithOrientation(Stripes(720, 1280, SKEncodedImageFormat.Jpeg, SKColors.Red, SKColors.Blue), 6);

        var result = await Process(jpeg, AvatarImageKind.Jpeg, Full);

        using var banner = Decode(result.Banner);
        AssertNear(SKColors.Red, banner.Bitmap.GetPixel(640, 60));
        AssertNear(SKColors.Blue, banner.Bitmap.GetPixel(640, 660));
    }

    [Fact]
    public async Task Output_HasNoMetadata()
    {
        var jpeg = WithOrientation(Stripes(1280, 720, SKEncodedImageFormat.Jpeg, SKColors.Gray), 1);

        var result = await Process(jpeg, AvatarImageKind.Jpeg, Full);

        foreach (var webp in new[] { result.Card!, result.Banner! })
        {
            Assert.Equal(-1, webp.AsSpan().IndexOf("Exif"u8));
            Assert.Equal(-1, webp.AsSpan().IndexOf("EXIF"u8));
        }
    }

    [Fact]
    public async Task OverMaxPixels_IsTooLarge()
    {
        var png = Stripes(8001, 4, SKEncodedImageFormat.Png, SKColors.Gray);

        var result = await Process(png, AvatarImageKind.Png, Full);

        Assert.Equal(CourseCoverImageRejection.TooLarge, result.Rejection);
        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task AnAreaOutsideThePicture_IsRefused()
    {
        var png = Stripes(1280, 720, SKEncodedImageFormat.Png, SKColors.Gray);

        var result = await Process(png, AvatarImageKind.Png, CoverCropArea.Create(1, 0, 1280, 720));

        Assert.Equal(CourseCoverImageRejection.CropOutOfBounds, result.Rejection);
    }

    [Fact]
    public async Task APictureBelowTheMinimum_IsRefusedAsOutOfBounds()
    {
        // 019 research R3: only a modified client sends this; the browser refuses it first.
        var png = Stripes(320, 180, SKEncodedImageFormat.Png, SKColors.Gray);

        var result = await Process(png, AvatarImageKind.Png, CoverCropArea.Create(0, 0, 640, 360));

        Assert.Equal(CourseCoverImageRejection.CropOutOfBounds, result.Rejection);
    }

    [Fact]
    public async Task PngDeclaredAsJpeg_IsAFormatMismatch()
    {
        var result = await Process(Stripes(1280, 720, SKEncodedImageFormat.Png, SKColors.Gray), AvatarImageKind.Jpeg, Full);

        Assert.Equal(CourseCoverImageRejection.FormatMismatch, result.Rejection);
    }

    [Fact]
    public async Task NotAnImage_IsUnreadable()
    {
        var result = await Process("plain text"u8.ToArray(), AvatarImageKind.Png, Full);

        Assert.Equal(CourseCoverImageRejection.Unreadable, result.Rejection);
    }

    private Task<CourseCoverImageResult> Process(byte[] content, AvatarImageKind kind, CoverCropArea crop) =>
        processor.ProcessAsync(new MemoryStream(content), kind, crop, CancellationToken.None);

    /// <summary>A picture split into vertical stripes of <paramref name="colors"/>.</summary>
    private static byte[] Stripes(int width, int height, SKEncodedImageFormat format, params SKColor[] colors)
    {
        using var bitmap = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(bitmap))
        {
            var stripe = (float)width / colors.Length;
            for (var i = 0; i < colors.Length; i++)
            {
                using var paint = new SKPaint { Color = colors[i] };
                canvas.DrawRect(i * stripe, 0, stripe, height, paint);
            }
        }

        return Encode(bitmap, format);
    }

    private static byte[] Quadrants(int width, int height, SKColor topLeft, SKColor topRight, SKColor bottomLeft, SKColor bottomRight)
    {
        using var bitmap = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(bitmap))
        {
            float w = width / 2f;
            float h = height / 2f;
            foreach (var (x, y, color) in new[] { (0f, 0f, topLeft), (w, 0f, topRight), (0f, h, bottomLeft), (w, h, bottomRight) })
            {
                using var paint = new SKPaint { Color = color };
                canvas.DrawRect(x, y, w, h, paint);
            }
        }

        return Encode(bitmap, SKEncodedImageFormat.Png);
    }

    private static byte[] Encode(SKBitmap bitmap, SKEncodedImageFormat format)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, 95);
        return data.ToArray();
    }

    /// <summary>Puts an EXIF block with one Orientation tag right after the JPEG start marker.</summary>
    private static byte[] WithOrientation(byte[] jpeg, ushort orientation)
    {
        byte[] tiff =
        [
            (byte)'M', (byte)'M', 0x00, 0x2A, 0x00, 0x00, 0x00, 0x08,
            0x00, 0x01,
            0x01, 0x12, 0x00, 0x03, 0x00, 0x00, 0x00, 0x01,
            (byte)(orientation >> 8), (byte)orientation, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00
        ];
        byte[] payload = [.. "Exif\0\0"u8.ToArray(), .. tiff];
        var length = payload.Length + 2;
        byte[] segment = [0xFF, 0xE1, (byte)(length >> 8), (byte)length, .. payload];
        return [.. jpeg[..2], .. segment, .. jpeg[2..]];
    }

    private static Decoded Decode(byte[]? webp)
    {
        Assert.NotNull(webp);
        using var codec = SKCodec.Create(new MemoryStream(webp));
        Assert.NotNull(codec);
        return new Decoded(codec.EncodedFormat, SKBitmap.Decode(webp));
    }

    private static void AssertNear(SKColor expected, SKColor actual)
    {
        Assert.InRange(actual.Red, Math.Max(0, expected.Red - 40), Math.Min(255, expected.Red + 40));
        Assert.InRange(actual.Green, Math.Max(0, expected.Green - 40), Math.Min(255, expected.Green + 40));
        Assert.InRange(actual.Blue, Math.Max(0, expected.Blue - 40), Math.Min(255, expected.Blue + 40));
    }

    private sealed record Decoded(SKEncodedImageFormat Format, SKBitmap Bitmap) : IDisposable
    {
        public void Dispose() => Bitmap.Dispose();
    }
}
