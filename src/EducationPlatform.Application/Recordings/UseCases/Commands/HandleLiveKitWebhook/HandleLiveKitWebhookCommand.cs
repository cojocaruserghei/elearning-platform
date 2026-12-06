using MediatR;

namespace EducationPlatform.Application.Recordings.UseCases.Commands.HandleLiveKitWebhook;

/// <summary>A LiveKit webhook: the exact body bytes and the <c>Authorization</c> header (contracts/livekit-webhook.md).</summary>
public sealed record HandleLiveKitWebhookCommand(byte[] Body, string? Authorization)
    : IRequest<HandleLiveKitWebhookResult>;
