using EducationPlatform.Application.Recordings.Models;

namespace EducationPlatform.Application.Recordings.Interfaces;

/// <summary>
/// Signs the short-lived token that lets the anonymous playlist endpoint serve a recording (research R7).
/// Tokens are never logged.
/// </summary>
public interface IPlaybackTokenSigner
{
    string Sign(PlaybackToken token);

    /// <summary>False for a malformed, tampered, unknown-key or expired token.</summary>
    bool TryRead(string? token, out PlaybackToken playbackToken);
}
