using EducationPlatform.Application.Courses.Covers;
using EducationPlatform.Application.Courses.Covers.UseCases.Commands.UploadCourseCover;

namespace EducationPlatform.UnitTests.Application.Courses.Covers;

public sealed class UploadCourseCoverCommandValidatorTests
{
    private readonly UploadCourseCoverCommandValidator validator = new();

    private static UploadCourseCoverCommand Command(long length = 100, int width = 1280, int height = 720, int x = 0) =>
        new(Guid.NewGuid(), new MemoryStream(), length, x, 0, width, height);

    [Fact]
    public void A_valid_command_passes()
    {
        Assert.True(validator.Validate(Command()).IsValid);
    }

    [Fact]
    public void An_empty_file_is_refused()
    {
        Assert.False(validator.Validate(Command(length: 0)).IsValid);
    }

    [Fact]
    public void A_file_over_the_limit_is_refused()
    {
        Assert.True(validator.Validate(Command(length: CourseCoverRules.MaxBytes)).IsValid);
        Assert.False(validator.Validate(Command(length: CourseCoverRules.MaxBytes + 1)).IsValid);
    }

    [Theory]
    [InlineData(639, 360, 0)]
    [InlineData(1280, 800, 0)]
    [InlineData(1280, 720, -1)]
    public void An_invalid_crop_is_refused_on_the_crop_field(int width, int height, int x)
    {
        var result = validator.Validate(Command(width: width, height: height, x: x));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == "crop");
    }
}
