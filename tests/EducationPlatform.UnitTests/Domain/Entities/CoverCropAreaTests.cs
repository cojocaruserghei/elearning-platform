using EducationPlatform.Domain.Entities;

namespace EducationPlatform.UnitTests.Domain.Entities;

public class CoverCropAreaTests
{
    [Theory]
    [InlineData(0, 0, 640, 360)]
    [InlineData(10, 20, 1920, 1080)]
    [InlineData(0, 0, 1280, 720)]
    public void Create_accepts_16_by_9_areas_at_or_above_the_minimum(int x, int y, int width, int height)
    {
        var area = CoverCropArea.Create(x, y, width, height);

        Assert.Equal((x, y, width, height), (area.X, area.Y, area.Width, area.Height));
    }

    [Fact]
    public void Create_accepts_a_ratio_within_one_percent()
    {
        // 1281 / 720 is 0.08% off 16:9, as a browser rounding by a pixel gives.
        var area = CoverCropArea.Create(0, 0, 1281, 720);

        Assert.Equal(1281, area.Width);
    }

    [Theory]
    [InlineData(-1, 0, 640, 360)]
    [InlineData(0, -1, 640, 360)]
    [InlineData(0, 0, 639, 360)]
    [InlineData(0, 0, 640, 359)]
    [InlineData(0, 0, 320, 180)]
    [InlineData(0, 0, 1000, 1000)]
    [InlineData(0, 0, 1280, 760)]
    public void Create_refuses_invalid_areas(int x, int y, int width, int height)
    {
        Assert.Throws<ArgumentException>(() => CoverCropArea.Create(x, y, width, height));
        Assert.False(CoverCropArea.IsValid(x, y, width, height));
    }
}
