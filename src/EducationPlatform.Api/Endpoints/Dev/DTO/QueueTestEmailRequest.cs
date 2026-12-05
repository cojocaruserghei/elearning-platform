namespace EducationPlatform.Api.Endpoints.Dev.DTO;

public sealed class QueueTestEmailRequest
{
    public string To { get; set; } = string.Empty;

    /// <summary>en, ro or ru; anything else falls back to English.</summary>
    public string? Language { get; set; }
}
