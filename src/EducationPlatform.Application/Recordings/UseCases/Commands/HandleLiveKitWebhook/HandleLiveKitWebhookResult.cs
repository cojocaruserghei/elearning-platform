namespace EducationPlatform.Application.Recordings.UseCases.Commands.HandleLiveKitWebhook;

public sealed record HandleLiveKitWebhookResult(bool Succeeded, HandleLiveKitWebhookError? Error)
{
    public static HandleLiveKitWebhookResult Success() => new(true, null);

    public static HandleLiveKitWebhookResult Failure(HandleLiveKitWebhookError error) => new(false, error);
}
