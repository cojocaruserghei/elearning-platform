namespace EducationPlatform.Domain.Entities;

/// <summary>
/// The 16:9 area of the oriented picture a course cover is cut from (019 data-model.md, research R3).
/// Whether it fits inside the picture is checked after decoding, in the cover job.
/// </summary>
public sealed record CoverCropArea
{
    public const int MinWidth = 640;

    public const int MinHeight = 360;

    /// <summary>The allowed difference from 16:9, as a fraction: browsers can round by a pixel.</summary>
    public const double RatioTolerance = 0.01;

    private const double Ratio = 16d / 9d;

    private CoverCropArea(int x, int y, int width, int height)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
    }

    public int X { get; }

    public int Y { get; }

    public int Width { get; }

    public int Height { get; }

    /// <summary>Builds an area, or throws <see cref="ArgumentException"/> when it breaks a rule.</summary>
    public static CoverCropArea Create(int x, int y, int width, int height)
    {
        if (!IsValid(x, y, width, height))
        {
            throw new ArgumentException(
                $"A cover area must start at 0 or more, be at least {MinWidth} x {MinHeight} and be 16:9.");
        }

        return new CoverCropArea(x, y, width, height);
    }

    public static bool IsValid(int x, int y, int width, int height) =>
        x >= 0 &&
        y >= 0 &&
        width >= MinWidth &&
        height >= MinHeight &&
        Math.Abs(((double)width / height) - Ratio) <= Ratio * RatioTolerance;
}
