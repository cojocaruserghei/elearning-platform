using System.Text.Json;
using EducationPlatform.Infrastructure.Recordings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Options;

namespace EducationPlatform.UnitTests.Infrastructure.Recordings;

public sealed class RecordingSettingsValidatorTests
{
    // Test-only secrets: 32 bytes of 0x07 and of 0x08.
    public const string KeyOne = "BwcHBwcHBwcHBwcHBwcHBwcHBwcHBwcHBwcHBwcHBwc=";
    public const string KeyTwo = "CAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAg=";

    [Fact]
    public void Validate_ValidSettings_Succeeds() =>
        Assert.True(Validate(Valid(), Environments.Production).Succeeded);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("/recording-layout.html")]
    [InlineData("ftp://cdn.example.com/recording-layout.html")]
    public void Validate_BadLayoutUrl_Fails(string? url)
    {
        var settings = Valid();
        settings.LayoutUrl = url;

        AssertFails(settings, "Recordings:LayoutUrl");
    }

    [Fact]
    public void Validate_NoEgressStorageEndpoint_Succeeds()
    {
        var settings = Valid();
        settings.EgressStorageEndpoint = null;

        Assert.True(Validate(settings, Environments.Production).Succeeded);
    }

    [Theory]
    [InlineData("rustfs:9000")]
    [InlineData("/storage")]
    public void Validate_RelativeEgressStorageEndpoint_Fails(string endpoint)
    {
        var settings = Valid();
        settings.EgressStorageEndpoint = endpoint;

        AssertFails(settings, "Recordings:EgressStorageEndpoint");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public void Validate_PlaybackLinkMinutesOutOfRange_Fails(int minutes)
    {
        var settings = Valid();
        settings.PlaybackLinkMinutes = minutes;

        AssertFails(settings, "Recordings:PlaybackLinkMinutes");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    public void Validate_PlaybackLinkMinutesAtTheBounds_Succeeds(int minutes)
    {
        var settings = Valid();
        settings.PlaybackLinkMinutes = minutes;

        Assert.True(Validate(settings, Environments.Production).Succeeded);
    }

    [Fact]
    public void Validate_NoKeys_Fails()
    {
        var settings = Valid();
        settings.Playback.Keys.Clear();

        AssertFails(settings, "Recordings:Playback:Keys");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(256)]
    public void Validate_KeyIdOutOfRange_Fails(int id)
    {
        var settings = Valid();
        settings.Playback.Keys[0].Id = id;

        AssertFails(settings, "each Id must be between 1 and 255");
    }

    [Fact]
    public void Validate_DuplicateKeyIds_Fails()
    {
        var settings = Valid();
        settings.Playback.Keys[1].Id = settings.Playback.Keys[0].Id;

        AssertFails(settings, "each Id must be unique");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not base64!")]
    [InlineData("c2hvcnQ=")]
    public void Validate_WeakSecret_Fails(string? secret)
    {
        var settings = Valid();
        settings.Playback.Keys[0].Secret = secret;

        AssertFails(settings, "at least 32 bytes");
    }

    [Fact]
    public void Validate_DevelopmentSecretOutsideDevelopment_Fails()
    {
        var settings = Valid();
        settings.Playback.Keys[0].Secret = RecordingSettings.DevelopmentSecret;

        AssertFails(settings, "development secret");
        Assert.True(Validate(settings, Environments.Development).Succeeded);
    }

    [Fact]
    public void ValidateOnStart_ProductionWithTheCommittedSettings_ThrowsNamingTheMissingSettings()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(ApiDirectory(), "appsettings.json"))
            .Build();

        var exception = Assert.Throws<OptionsValidationException>(
            () => Build(configuration, Environments.Production).GetRequiredService<IOptions<RecordingSettings>>().Value);

        Assert.Contains("Recordings:LayoutUrl", exception.Message);
        Assert.Contains("Recordings:Playback:Keys", exception.Message);
    }

    [Fact]
    public void ValidateOnStart_TheDevelopmentSettings_PassOnlyInDevelopment()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(ApiDirectory(), "appsettings.json"))
            .AddJsonFile(Path.Combine(ApiDirectory(), "appsettings.Development.json"))
            .Build();

        Assert.NotNull(Build(configuration, Environments.Development).GetRequiredService<IOptions<RecordingSettings>>().Value);

        var exception = Assert.Throws<OptionsValidationException>(
            () => Build(configuration, Environments.Production).GetRequiredService<IOptions<RecordingSettings>>().Value);
        Assert.Contains("development secret", exception.Message);
    }

    [Theory]
    [InlineData("appsettings.json")]
    [InlineData("appsettings.Development.json")]
    public void CommittedSettings_HoldNoKeyOtherThanThePublishedDevelopmentKey(string fileName)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(ApiDirectory(), fileName)));

        if (!document.RootElement.TryGetProperty("Recordings", out var recordings) ||
            !recordings.TryGetProperty("Playback", out var playback) ||
            !playback.TryGetProperty("Keys", out var keys))
        {
            return;
        }

        foreach (var key in keys.EnumerateArray())
        {
            Assert.Equal(RecordingSettings.DevelopmentSecret, key.GetProperty("Secret").GetString());
        }
    }

    private static ServiceProvider Build(IConfiguration configuration, string environment)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IHostEnvironment>(new HostingEnvironment { EnvironmentName = environment });
        services.AddOptions<RecordingSettings>()
            .Bind(configuration.GetSection(RecordingSettings.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<RecordingSettings>, RecordingSettingsValidator>();
        return services.BuildServiceProvider();
    }

    private static string ApiDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EducationPlatform.slnx")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(
            directory?.FullName ?? throw new InvalidOperationException("Repository root not found."),
            "src",
            "EducationPlatform.Api");
    }

    private static void AssertFails(RecordingSettings settings, string expected)
    {
        var result = Validate(settings, Environments.Production);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures!, failure => failure.Contains(expected, StringComparison.Ordinal));
    }

    private static ValidateOptionsResult Validate(RecordingSettings settings, string environment) =>
        new RecordingSettingsValidator(new HostingEnvironment { EnvironmentName = environment })
            .Validate(null, settings);

    public static RecordingSettings Valid() => new()
    {
        LayoutUrl = "https://app.example.com/recording-layout.html",
        EgressStorageEndpoint = "http://rustfs:9000",
        PlaybackLinkMinutes = 10,
        Playback = new PlaybackSettings
        {
            Keys =
            [
                new PlaybackKey { Id = 1, Secret = KeyOne },
                new PlaybackKey { Id = 2, Secret = KeyTwo }
            ]
        }
    };
}
