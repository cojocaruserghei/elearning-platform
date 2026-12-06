using EducationPlatform.Application.Recordings.Interfaces;
using EducationPlatform.Application.Recordings.Models;
using Livekit.Server.Sdk.Dotnet;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.LiveKit;

/// <summary>
/// Verifies LiveKit webhooks with the API key and secret: the signed token, its expiry and the body's
/// SHA-256 (spec 013 FR-004, research R3). Any failure returns null; nothing about the request is logged.
/// </summary>
public sealed class LiveKitWebhookVerifier(IOptions<LiveKitOptions> options) : ILiveKitWebhookVerifier
{
    private readonly WebhookReceiver _receiver = new(options.Value.ApiKey, options.Value.ApiSecret);

    public LiveKitEgressEvent? Verify(byte[] body, string? authorization)
    {
        ArgumentNullException.ThrowIfNull(body);

        if (string.IsNullOrWhiteSpace(authorization))
        {
            return null;
        }

        WebhookEvent webhook;
        try
        {
            webhook = _receiver.Receive(body, authorization, skipAuth: false, ignoreUnknownFields: true);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return null;
        }

        var kind = LiveKitEgressMapping.ToKind(webhook.Event);
        if (kind == EgressKind.Other || webhook.EgressInfo is null)
        {
            return LiveKitEgressEvent.NotEgress;
        }

        return LiveKitEgressMapping.ToEvent(webhook.EgressInfo, kind);
    }
}
