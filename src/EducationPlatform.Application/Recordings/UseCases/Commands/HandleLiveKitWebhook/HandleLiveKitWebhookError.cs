namespace EducationPlatform.Application.Recordings.UseCases.Commands.HandleLiveKitWebhook;

public enum HandleLiveKitWebhookError
{
    /// <summary>Missing or bad token, wrong key, expired, or body hash mismatch (401).</summary>
    InvalidSignature,

    /// <summary>The recording changed while the event was applied (500, so LiveKit retries).</summary>
    ConcurrentChange
}
