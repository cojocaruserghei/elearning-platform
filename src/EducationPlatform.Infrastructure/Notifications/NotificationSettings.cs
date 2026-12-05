namespace EducationPlatform.Infrastructure.Notifications;

/// <summary>The <c>Notifications</c> section (spec 011 contracts/configuration.md).</summary>
public sealed class NotificationSettings
{
    public const string SectionName = "Notifications";

    /// <summary>
    /// The published Development key's secret ("DEVELOPMENT ONLY unsubscribe key"). It is public on
    /// purpose and refused in every other environment.
    /// </summary>
    public const string DevelopmentSecret = "REVWRUxPUE1FTlQgT05MWSB1bnN1YnNjcmliZSBrZXk=";

    /// <summary>The API's public origin, for the one-click List-Unsubscribe URL (research R10).</summary>
    public string? ApiPublicBaseUrl { get; set; }

    public UnsubscribeSettings Unsubscribe { get; set; } = new();

    /// <summary>How long notifications are kept (FR-009).</summary>
    public TimeSpan Retention { get; set; } = TimeSpan.FromDays(180);

    public DigestSettings Digest { get; set; } = new();
}

public sealed class UnsubscribeSettings
{
    /// <summary>Signing keys; the highest <see cref="UnsubscribeKey.Id"/> signs (research R9).</summary>
    public List<UnsubscribeKey> Keys { get; set; } = [];
}

public sealed class UnsubscribeKey
{
    public const int MinSecretBytes = 32;

    /// <summary>1–255, unique.</summary>
    public int Id { get; set; }

    /// <summary>Base64 of at least 32 bytes. Secret store only outside Development.</summary>
    public string? Secret { get; set; }
}

public sealed class DigestSettings
{
    public const int MaxBatchSize = 500;

    /// <summary>Users per save (research R6).</summary>
    public int BatchSize { get; set; } = 50;
}
