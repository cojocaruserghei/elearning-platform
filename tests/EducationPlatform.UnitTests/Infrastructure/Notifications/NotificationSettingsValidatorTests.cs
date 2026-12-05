using System.Text.Json;
using EducationPlatform.Infrastructure.Notifications;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Options;

namespace EducationPlatform.UnitTests.Infrastructure.Notifications;

public sealed class NotificationSettingsValidatorTests
{
    [Fact]
    public void Validate_ValidSettings_Succeeds()
    {
        Assert.True(Validate(Valid(), Environments.Production).Succeeded);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("/api")]
    [InlineData("ftp://api.example.com")]
    public void Validate_BadApiPublicBaseUrl_Fails(string? url)
    {
        var settings = Valid();
        settings.ApiPublicBaseUrl = url;

        AssertFails(settings, "Notifications:ApiPublicBaseUrl");
    }

    [Fact]
    public void Validate_NoKeys_Fails()
    {
        AssertFails(NotificationTestSettings.With(), "Notifications:Unsubscribe:Keys");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(256)]
    public void Validate_KeyIdOutOfRange_Fails(int id)
    {
        AssertFails(NotificationTestSettings.With((id, NotificationTestSettings.KeyOne)), "Id must be between 1 and 255");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(255)]
    public void Validate_KeyIdAtTheBounds_Succeeds(int id)
    {
        Assert.True(Validate(NotificationTestSettings.With((id, NotificationTestSettings.KeyOne)), Environments.Production).Succeeded);
    }

    [Fact]
    public void Validate_DuplicateKeyId_Fails()
    {
        AssertFails(
            NotificationTestSettings.With((1, NotificationTestSettings.KeyOne), (1, NotificationTestSettings.KeyTwo)),
            "unique");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not base64!")]
    [InlineData("AQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQ==")] // 31 bytes
    public void Validate_BadSecret_Fails(string? secret)
    {
        AssertFails(NotificationTestSettings.With((1, secret!)), "at least 32 bytes");
    }

    [Fact]
    public void Validate_DevelopmentSecret_FailsOutsideDevelopment()
    {
        var settings = NotificationTestSettings.With((1, NotificationSettings.DevelopmentSecret));

        AssertFails(settings, "development secret", Environments.Production);
        AssertFails(settings, "development secret", Environments.Staging);
        Assert.True(Validate(settings, Environments.Development).Succeeded);
    }

    [Fact]
    public void Validate_RetentionUnderOneDay_Fails()
    {
        var settings = Valid();
        settings.Retention = TimeSpan.FromHours(23);

        AssertFails(settings, "Notifications:Retention");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(501)]
    public void Validate_BatchSizeOutOfRange_Fails(int batchSize)
    {
        var settings = Valid();
        settings.Digest.BatchSize = batchSize;

        AssertFails(settings, "Notifications:Digest:BatchSize");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(500)]
    public void Validate_BatchSizeAtTheBounds_Succeeds(int batchSize)
    {
        var settings = Valid();
        settings.Digest.BatchSize = batchSize;

        Assert.True(Validate(settings, Environments.Production).Succeeded);
    }

    [Fact]
    public void ValidateOnStart_ProductionWithTheCommittedSettings_ThrowsNamingTheKeys()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(ApiDirectory(), "appsettings.json"))
            .Build();

        var exception = Assert.Throws<OptionsValidationException>(
            () => Build(configuration, Environments.Production).GetRequiredService<IOptions<NotificationSettings>>().Value);

        Assert.Contains("Notifications:Unsubscribe:Keys", exception.Message);
        Assert.Contains("Notifications:ApiPublicBaseUrl", exception.Message);
    }

    [Fact]
    public void ValidateOnStart_ProductionWithTheDevelopmentSettings_RefusesTheDevelopmentKey()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(ApiDirectory(), "appsettings.json"))
            .AddJsonFile(Path.Combine(ApiDirectory(), "appsettings.Development.json"))
            .Build();

        var exception = Assert.Throws<OptionsValidationException>(
            () => Build(configuration, Environments.Production).GetRequiredService<IOptions<NotificationSettings>>().Value);

        Assert.Contains("development secret", exception.Message);
        Assert.True(Build(configuration, Environments.Development).GetRequiredService<IOptions<NotificationSettings>>().Value is not null);
    }

    [Theory]
    [InlineData("appsettings.json")]
    [InlineData("appsettings.Development.json")]
    public void CommittedSettings_HoldNoKeyOtherThanThePublishedDevelopmentKey(string fileName)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(ApiDirectory(), fileName)));

        if (!document.RootElement.TryGetProperty("Notifications", out var notifications) ||
            !notifications.TryGetProperty("Unsubscribe", out var unsubscribe) ||
            !unsubscribe.TryGetProperty("Keys", out var keys))
        {
            return;
        }

        foreach (var key in keys.EnumerateArray())
        {
            Assert.Equal(NotificationSettings.DevelopmentSecret, key.GetProperty("Secret").GetString());
        }
    }

    private static ServiceProvider Build(IConfiguration configuration, string environment)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IHostEnvironment>(new HostingEnvironment { EnvironmentName = environment });
        services.AddOptions<NotificationSettings>()
            .Bind(configuration.GetSection(NotificationSettings.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<NotificationSettings>, NotificationSettingsValidator>();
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

    private static void AssertFails(NotificationSettings settings, string expected, string environment = "Production")
    {
        var result = Validate(settings, environment);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures!, failure => failure.Contains(expected, StringComparison.Ordinal));
    }

    private static ValidateOptionsResult Validate(NotificationSettings settings, string environment) =>
        new NotificationSettingsValidator(new HostingEnvironment { EnvironmentName = environment })
            .Validate(null, settings);

    private static NotificationSettings Valid() =>
        NotificationTestSettings.With((1, NotificationTestSettings.KeyOne), (2, NotificationTestSettings.KeyTwo));
}
