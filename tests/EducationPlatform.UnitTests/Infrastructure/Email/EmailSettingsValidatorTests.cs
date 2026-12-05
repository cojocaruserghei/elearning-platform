using System.Text.Json;
using EducationPlatform.Infrastructure.Email;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Options;

namespace EducationPlatform.UnitTests.Infrastructure.Email;

public sealed class EmailSettingsValidatorTests
{
    [Fact]
    public void Validate_ProductionSettings_Succeeds()
    {
        var result = Validate(Valid(), Environments.Production);

        Assert.True(result.Succeeded, result.FailureMessage);
    }

    [Fact]
    public void Validate_DevelopmentWithoutHostOrFrom_Succeeds()
    {
        var settings = Valid();
        settings.Smtp.Host = null;
        settings.From.Address = null;
        settings.Smtp.Security = SmtpSecurity.None;

        var result = Validate(settings, Environments.Development);

        Assert.True(result.Succeeded, result.FailureMessage);
    }

    [Fact]
    public void Validate_ProductionWithoutHost_FailsNamingTheKey()
    {
        var settings = Valid();
        settings.Smtp.Host = " ";

        var result = Validate(settings, Environments.Production);

        Assert.True(result.Failed);
        Assert.Contains("Email:Smtp:Host", result.FailureMessage);
    }

    [Fact]
    public void Validate_ProductionWithoutFromAddress_FailsNamingTheKey()
    {
        var settings = Valid();
        settings.From.Address = null;

        var result = Validate(settings, Environments.Production);

        Assert.True(result.Failed);
        Assert.Contains("Email:From:Address", result.FailureMessage);
    }

    [Fact]
    public void Validate_ProductionWithoutTls_Fails()
    {
        var settings = Valid();
        settings.Smtp.Security = SmtpSecurity.None;

        var result = Validate(settings, Environments.Production);

        Assert.True(result.Failed);
        Assert.Contains("Email:Smtp:Security", result.FailureMessage);
    }

    public static TheoryData<string, Action<EmailSettings>> InvalidSettings => new()
    {
        { "Email:Smtp:Port", s => s.Smtp.Port = 0 },
        { "Email:Smtp:Port", s => s.Smtp.Port = 65536 },
        { "Email:Smtp:Security", s => s.Smtp.Security = (SmtpSecurity)42 },
        { "Email:From:Address", s => s.From.Address = "not an address" },
        { "Email:From:Name", s => s.From.Name = "" },
        { "Email:From:Name", s => s.From.Name = new string('n', 101) },
        { "Email:PublicBaseUrl", s => s.PublicBaseUrl = null },
        { "Email:PublicBaseUrl", s => s.PublicBaseUrl = "/relative" },
        { "Email:PublicBaseUrl", s => s.PublicBaseUrl = "ftp://example.com" },
        { "Email:Sending:BatchSize", s => s.Sending.BatchSize = 0 },
        { "Email:Sending:BatchSize", s => s.Sending.BatchSize = 1001 },
        { "Email:Sending:MaxPerMinute", s => s.Sending.MaxPerMinute = 0 },
        { "Email:Sending:MaxPerMinute", s => s.Sending.MaxPerMinute = 100_001 },
        { "Email:Sending:MaxAttempts", s => s.Sending.MaxAttempts = 0 },
        { "Email:Sending:MaxAttempts", s => s.Sending.MaxAttempts = 11 },
        { "Email:Sending:RetryDelays", s => s.Sending.MaxAttempts = 6 },
        { "Email:Sending:RetryDelays", s => s.Sending.RetryDelays = [TimeSpan.FromMinutes(1)] },
        { "Email:Sending:RetryDelays", s => s.Sending.RetryDelays = [TimeSpan.Zero, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1)] },
        { "Email:Sending:ClaimTimeout", s => s.Sending.ClaimTimeout = TimeSpan.FromSeconds(30) },
        { "Email:Sending:ClaimTimeout", s => s.Sending.ClaimTimeout = TimeSpan.FromMinutes(61) },
        { "Email:Retention", s => s.Retention = TimeSpan.FromHours(23) }
    };

    [Theory]
    [MemberData(nameof(InvalidSettings))]
    public void Validate_InvalidValue_FailsNamingTheKey(string key, Action<EmailSettings> change)
    {
        var settings = Valid();
        change(settings);

        var result = Validate(settings, Environments.Development);

        Assert.True(result.Failed);
        Assert.Contains(key, result.FailureMessage);
    }

    [Fact]
    public void Validate_FewerAttemptsThanDelays_Succeeds()
    {
        var settings = Valid();
        settings.Sending.MaxAttempts = 1;
        settings.Sending.RetryDelays = [];

        var result = Validate(settings, Environments.Development);

        Assert.True(result.Succeeded, result.FailureMessage);
    }

    [Theory]
    [InlineData("Email:Smtp:Host")]
    [InlineData("Email:From:Address")]
    public void ValidateOnStart_ProductionWithoutKey_ThrowsNamingTheKey(string key)
    {
        var values = new Dictionary<string, string?>
        {
            ["Email:Smtp:Host"] = "smtp.example.com",
            ["Email:From:Address"] = "no-reply@example.com",
            ["Email:PublicBaseUrl"] = "https://app.example.com",
            [key] = null
        };

        var services = new ServiceCollection();
        services.AddSingleton<IHostEnvironment>(new HostingEnvironment { EnvironmentName = Environments.Production });
        services.AddOptions<EmailSettings>()
            .Bind(new ConfigurationBuilder().AddInMemoryCollection(values).Build().GetSection(EmailSettings.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<EmailSettings>, EmailSettingsValidator>();

        using var provider = services.BuildServiceProvider();

        var exception = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IOptions<EmailSettings>>().Value);
        Assert.Contains(key, exception.Message);
    }

    [Theory]
    [InlineData("appsettings.json")]
    [InlineData("appsettings.Development.json")]
    public void CommittedSettings_HoldNoSmtpCredentials(string fileName)
    {
        var path = Path.Combine(RepositoryRoot(), "src", "EducationPlatform.Api", fileName);
        using var document = JsonDocument.Parse(File.ReadAllText(path));

        if (document.RootElement.TryGetProperty("Email", out var email) &&
            email.TryGetProperty("Smtp", out var smtp))
        {
            Assert.False(smtp.TryGetProperty("UserName", out _), $"{fileName} must not hold Email:Smtp:UserName.");
            Assert.False(smtp.TryGetProperty("Password", out _), $"{fileName} must not hold Email:Smtp:Password.");
        }
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EducationPlatform.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    private static ValidateOptionsResult Validate(EmailSettings settings, string environment) =>
        new EmailSettingsValidator(new HostingEnvironment { EnvironmentName = environment })
            .Validate(null, settings);

    private static EmailSettings Valid() => new()
    {
        Smtp = new SmtpSettings { Host = "smtp.example.com", Port = 587, Security = SmtpSecurity.StartTls },
        From = new FromSettings { Address = "no-reply@example.com", Name = "Education Platform" },
        PublicBaseUrl = "https://app.example.com"
    };
}
