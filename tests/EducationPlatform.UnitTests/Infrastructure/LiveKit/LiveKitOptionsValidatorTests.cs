using EducationPlatform.Infrastructure.LiveKit;

namespace EducationPlatform.UnitTests.Infrastructure.LiveKit;

public sealed class LiveKitOptionsValidatorTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("wss://192.168.0.10:7443")]
    [InlineData("https://classes.example.test")]
    public void Validate_PublicUrlEmptyOrAbsolute_Succeeds(string? publicUrl)
    {
        var result = new LiveKitOptionsValidator().Validate(null, Options(publicUrl));

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData("/livekit")]
    [InlineData("ftp://192.168.0.10")]
    public void Validate_PublicUrlInvalid_Fails(string publicUrl)
    {
        var result = new LiveKitOptionsValidator().Validate(null, Options(publicUrl));

        Assert.True(result.Failed);
        Assert.Contains("PublicUrl", result.FailureMessage);
    }

    private static LiveKitOptions Options(string? publicUrl) => new()
    {
        Url = "http://localhost:7880",
        PublicUrl = publicUrl,
        ApiKey = "key",
        ApiSecret = "secret",
        TokenLifetimeMinutes = 60,
    };
}
