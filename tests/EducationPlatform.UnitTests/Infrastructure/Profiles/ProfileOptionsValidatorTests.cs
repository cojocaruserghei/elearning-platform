using EducationPlatform.Application.Profiles.Services;
using EducationPlatform.Infrastructure.Profiles;

namespace EducationPlatform.UnitTests.Infrastructure.Profiles;

/// <summary>data-model.md "Settings": every <c>ProfileOptions</c> value must be positive.</summary>
public sealed class ProfileOptionsValidatorTests
{
    private readonly ProfileOptionsValidator validator = new();

    [Fact]
    public void Defaults_AreValid_AndMatchTheDataModel()
    {
        var options = new ProfileOptions();

        Assert.True(validator.Validate(null, options).Succeeded);
        Assert.Equal(2 * 1024 * 1024, options.AvatarMaxBytes);
        Assert.Equal(4096, options.AvatarMaxPixels);
        Assert.Equal(256, options.AvatarSize);
        Assert.Equal(60, options.AvatarLinkMinutes);
        Assert.Equal(10, options.PendingRescanAfterMinutes);
    }

    public static TheoryData<ProfileOptions, string> Invalid => new()
    {
        { new ProfileOptions { AvatarMaxBytes = 0 }, "AvatarMaxBytes" },
        { new ProfileOptions { AvatarMaxPixels = 0 }, "AvatarMaxPixels" },
        { new ProfileOptions { AvatarSize = -1 }, "AvatarSize" },
        { new ProfileOptions { AvatarLinkMinutes = 0 }, "AvatarLinkMinutes" },
        { new ProfileOptions { PendingRescanAfterMinutes = 0 }, "PendingRescanAfterMinutes" }
    };

    [Theory]
    [MemberData(nameof(Invalid))]
    public void NonPositiveValues_Fail(ProfileOptions options, string setting)
    {
        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(setting, result.FailureMessage);
    }
}
