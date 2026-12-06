using EducationPlatform.Application.Profiles.Interfaces;
using EducationPlatform.Application.Profiles.Services;
using EducationPlatform.Infrastructure.Images;
using SkiaSharp;

namespace EducationPlatform.UnitTests.Infrastructure.Images;

/// <summary>014 research R4, with images drawn in the test.</summary>
public sealed class SkiaAvatarImageProcessorTests
{
    private readonly SkiaAvatarImageProcessor processor = new(new ProfileOptions());

    [Theory]
    [InlineData(SKEncodedImageFormat.Jpeg, AvatarImageKind.Jpeg)]
    [InlineData(SKEncodedImageFormat.Png, AvatarImageKind.Png)]
    [InlineData(SKEncodedImageFormat.Webp, AvatarImageKind.Webp)]
    public async Task EachFormat_BecomesA256SquareWebp(SKEncodedImageFormat format, AvatarImageKind kind)
    {
        var result = await Process(Draw(120, 90, format, SKColors.Green), kind);

        using var output = Decode(result);
        Assert.Equal(SKEncodedImageFormat.Webp, output.Format);
        Assert.Equal(256, output.Bitmap.Width);
        Assert.Equal(256, output.Bitmap.Height);
    }

    [Fact]
    public async Task Landscape_IsCenterCropped()
    {
        var png = Draw(300, 100, SKEncodedImageFormat.Png, SKColors.Red, SKColors.Lime, SKColors.Blue);

        using var output = Decode(await Process(png, AvatarImageKind.Png));

        // Only the middle third is left.
        AssertNear(SKColors.Lime, output.Bitmap.GetPixel(8, 128));
        AssertNear(SKColors.Lime, output.Bitmap.GetPixel(248, 128));
    }

    [Fact]
    public async Task ExifOrientation6_ComesOutUpright()
    {
        // Stored 80×40: red left, blue right. Orientation 6 means "turn 90° clockwise to view": red on top.
        var jpeg = WithOrientation(Draw(80, 40, SKEncodedImageFormat.Jpeg, SKColors.Red, SKColors.Blue), 6);

        using var output = Decode(await Process(jpeg, AvatarImageKind.Jpeg));

        AssertNear(SKColors.Red, output.Bitmap.GetPixel(128, 30));
        AssertNear(SKColors.Blue, output.Bitmap.GetPixel(128, 226));
    }

    [Fact]
    public async Task Output_HasNoExif()
    {
        var jpeg = WithOrientation(Draw(64, 64, SKEncodedImageFormat.Jpeg, SKColors.Gray), 1);

        var result = await Process(jpeg, AvatarImageKind.Jpeg);

        Assert.Equal(-1, IndexOf(result.Webp!, "Exif"u8.ToArray()));
        Assert.Equal(-1, IndexOf(result.Webp!, "EXIF"u8.ToArray()));
    }

    [Fact]
    public async Task OverMaxPixels_IsTooLarge()
    {
        var png = Draw(4097, 4, SKEncodedImageFormat.Png, SKColors.Gray);

        var result = await Process(png, AvatarImageKind.Png);

        Assert.Equal(AvatarImageRejection.TooLarge, result.Rejection);
        Assert.Null(result.Webp);
    }

    [Theory]
    [InlineData(20)]
    [InlineData(2)]
    public async Task Truncated_IsUnreadable(int divisor)
    {
        var png = Draw(200, 200, SKEncodedImageFormat.Png, SKColors.Red, SKColors.Blue);

        var result = await Process(png[..(png.Length / divisor)], AvatarImageKind.Png);

        Assert.Equal(AvatarImageRejection.Unreadable, result.Rejection);
    }

    [Fact]
    public async Task PngDeclaredAsJpeg_IsAFormatMismatch()
    {
        var result = await Process(Draw(10, 10, SKEncodedImageFormat.Png, SKColors.Gray), AvatarImageKind.Jpeg);

        Assert.Equal(AvatarImageRejection.FormatMismatch, result.Rejection);
    }

    [Fact]
    public async Task NotAnImage_IsUnreadable()
    {
        var result = await Process("plain text"u8.ToArray(), AvatarImageKind.Png);

        Assert.Equal(AvatarImageRejection.Unreadable, result.Rejection);
    }

    private Task<AvatarImageResult> Process(byte[] content, AvatarImageKind kind) =>
        processor.ProcessAsync(new MemoryStream(content), kind, CancellationToken.None);

    /// <summary>An image split into vertical stripes of <paramref name="colors"/>.</summary>
    private static byte[] Draw(int width, int height, SKEncodedImageFormat format, params SKColor[] colors)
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

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, 95);
        return data.ToArray();
    }

    /// <summary>Puts an EXIF block with one Orientation tag right after the JPEG start marker.</summary>
    private static byte[] WithOrientation(byte[] jpeg, ushort orientation)
    {
        byte[] tiff =
        [
            (byte)'M', (byte)'M', 0x00, 0x2A, 0x00, 0x00, 0x00, 0x08, // big-endian header, IFD at 8
            0x00, 0x01, // one entry
            0x01, 0x12, 0x00, 0x03, 0x00, 0x00, 0x00, 0x01, // Orientation, SHORT, count 1
            (byte)(orientation >> 8), (byte)orientation, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00 // no next IFD
        ];
        byte[] payload = [.. "Exif\0\0"u8.ToArray(), .. tiff];
        var length = payload.Length + 2;
        byte[] segment = [0xFF, 0xE1, (byte)(length >> 8), (byte)length, .. payload];
        return [.. jpeg[..2], .. segment, .. jpeg[2..]];
    }

    private static Decoded Decode(AvatarImageResult result)
    {
        Assert.Null(result.Rejection);
        using var codec = SKCodec.Create(new MemoryStream(result.Webp!));
        Assert.NotNull(codec);
        return new Decoded(codec.EncodedFormat, SKBitmap.Decode(result.Webp!));
    }

    private static void AssertNear(SKColor expected, SKColor actual)
    {
        Assert.InRange(actual.Red, Math.Max(0, expected.Red - 40), Math.Min(255, expected.Red + 40));
        Assert.InRange(actual.Green, Math.Max(0, expected.Green - 40), Math.Min(255, expected.Green + 40));
        Assert.InRange(actual.Blue, Math.Max(0, expected.Blue - 40), Math.Min(255, expected.Blue + 40));
    }

    private static int IndexOf(byte[] haystack, byte[] needle) =>
        haystack.AsSpan().IndexOf(needle);

    private sealed record Decoded(SKEncodedImageFormat Format, SKBitmap Bitmap) : IDisposable
    {
        public void Dispose() => Bitmap.Dispose();
    }
}
