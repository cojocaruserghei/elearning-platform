using EducationPlatform.Application.Recordings.Models;

namespace EducationPlatform.Application.Recordings.Interfaces;

/// <summary>Checks a LiveKit webhook's signed token and body hash (spec 013 FR-004, research R3).</summary>
public interface ILiveKitWebhookVerifier
{
    /// <summary>
    /// The verified event, <see cref="LiveKitEgressEvent.NotEgress"/> for other events, or null when the
    /// signature, key, expiry or body hash is wrong.
    /// </summary>
    LiveKitEgressEvent? Verify(byte[] body, string? authorization);
}
