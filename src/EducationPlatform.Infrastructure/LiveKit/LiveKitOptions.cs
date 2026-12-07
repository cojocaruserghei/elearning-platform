namespace EducationPlatform.Infrastructure.LiveKit;

public sealed class LiveKitOptions
{
    public const string SectionName = "LiveKit";

    /// <summary>The address the API uses to reach LiveKit.</summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// The address browsers use to reach LiveKit, when it differs from <see cref="Url"/> (for example behind the
    /// HTTPS proxy of a local-network setup, docs/local-network.md). Empty means <see cref="Url"/>.
    /// </summary>
    public string? PublicUrl { get; set; }

    public string ApiKey { get; set; } = string.Empty;

    public string ApiSecret { get; set; } = string.Empty;

    public int TokenLifetimeMinutes { get; set; } = 60;
}
