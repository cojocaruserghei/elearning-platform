namespace EducationPlatform.Infrastructure.Scanning;

/// <summary>The <c>ClamAv</c> section (spec 012 research R6).</summary>
public sealed class ClamAvOptions
{
    public const string SectionName = "ClamAv";

    public string Host { get; set; } = "localhost";

    public int Port { get; set; } = 3310;

    public int TimeoutSeconds { get; set; } = 60;
}
