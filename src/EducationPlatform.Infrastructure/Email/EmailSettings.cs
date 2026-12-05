namespace EducationPlatform.Infrastructure.Email;

/// <summary>
/// The <c>Email</c> configuration section (spec 009 contracts/configuration.md). The SMTP user name
/// and password come only from user secrets or the environment, never from appsettings (FR-007).
/// </summary>
public sealed class EmailSettings
{
    public const string SectionName = "Email";

    public SmtpSettings Smtp { get; set; } = new();

    public FromSettings From { get; set; } = new();

    /// <summary>The frontend origin used to build links in emails.</summary>
    public string? PublicBaseUrl { get; set; }

    public SendingSettings Sending { get; set; } = new();

    /// <summary>How long Sent and Failed rows are kept after their last attempt (FR-008).</summary>
    public TimeSpan Retention { get; set; } = TimeSpan.FromDays(30);
}

public enum SmtpSecurity
{
    None,
    StartTls,
    SslOnConnect,
    Auto
}

public sealed class SmtpSettings
{
    public string? Host { get; set; }

    public int Port { get; set; } = 587;

    public SmtpSecurity Security { get; set; } = SmtpSecurity.Auto;

    public string? UserName { get; set; }

    public string? Password { get; set; }
}

public sealed class FromSettings
{
    public const int NameMaxLength = 100;

    public string? Address { get; set; }

    public string Name { get; set; } = "Education Platform";
}

public sealed class SendingSettings
{
    public static readonly IReadOnlyList<TimeSpan> DefaultRetryDelays =
    [
        TimeSpan.FromMinutes(1),
        TimeSpan.FromMinutes(5),
        TimeSpan.FromMinutes(15),
        TimeSpan.FromHours(1)
    ];

    public int BatchSize { get; set; } = 100;

    /// <summary>Sending attempts per minute, across all API instances together (research R7).</summary>
    public int MaxPerMinute { get; set; } = 600;

    /// <summary>Total attempts before an email is Failed.</summary>
    public int MaxAttempts { get; set; } = 5;

    /// <summary>
    /// The delay after each failed attempt. <c>null</c> means <see cref="DefaultRetryDelays"/>; an
    /// array (not a list with defaults) so configuration replaces the values instead of adding to them.
    /// </summary>
    public TimeSpan[]? RetryDelays { get; set; }

    public TimeSpan ClaimTimeout { get; set; } = TimeSpan.FromMinutes(5);

    public IReadOnlyList<TimeSpan> EffectiveRetryDelays => RetryDelays ?? DefaultRetryDelays;
}
