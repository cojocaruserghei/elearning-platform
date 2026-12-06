namespace EducationPlatform.Api.Endpoints.Recordings.DTO;

/// <summary>
/// The body of <c>POST /api/webhooks/livekit</c> as the OpenAPI document shows it: LiveKit's
/// <c>WebhookEvent</c> in protobuf JSON (013 contracts/livekit-webhook.md). Only for the description;
/// the endpoint reads the raw bytes, because the signed token holds their hash. Egress events also carry
/// <c>egressInfo</c>.
/// </summary>
public sealed class LiveKitWebhookEventDocument
{
    /// <summary>The event name, such as <c>egress_started</c> or <c>egress_ended</c>.</summary>
    public string Event { get; set; } = string.Empty;

    /// <summary>LiveKit's unique ID of the event.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Seconds since the epoch, as protobuf JSON writes an int64 (a string).</summary>
    public string? CreatedAt { get; set; }
}
