using EducationPlatform.Api.Endpoints.Recordings.DTO;
using EducationPlatform.Application.Recordings.UseCases.Commands.HandleLiveKitWebhook;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Recordings;

/// <summary>
/// Spec 013 FR-004 (contracts/livekit-webhook.md): LiveKit posts room events here. Anonymous because the
/// signed <c>Authorization</c> token and the body hash are the authentication. Reads the exact body bytes;
/// 401 for a bad signature, 500 for a concurrency conflict so LiveKit retries, 200 otherwise. The body and
/// the token are never logged.
/// </summary>
public sealed class LiveKitWebhookEndpoint(ISender sender) : EndpointWithoutRequest
{
    /// <summary>LiveKit's events are a few kilobytes; anything larger is refused unread.</summary>
    public const int MaxBodyBytes = 1024 * 1024;

    public override void Configure()
    {
        Post("/api/webhooks/livekit");
        AllowAnonymous();

        // The raw body is hashed, so FastEndpoints must not bind it. The document type only describes it:
        // the OpenAPI generator refuses a request type without public properties, such as object.
        Description(builder => builder.Accepts<LiveKitWebhookEventDocument>("application/webhook+json", "application/json"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var body = await ReadBodyAsync(HttpContext.Request, ct);
        if (body is null)
        {
            await Send.ResultAsync(TypedResults.StatusCode(StatusCodes.Status413PayloadTooLarge));
            return;
        }

        var authorization = HttpContext.Request.Headers.Authorization.ToString();
        var result = await sender.Send(
            new HandleLiveKitWebhookCommand(body, string.IsNullOrEmpty(authorization) ? null : authorization),
            ct);

        if (result.Succeeded)
        {
            await Send.OkAsync(ct);
            return;
        }

        switch (result.Error)
        {
            case HandleLiveKitWebhookError.InvalidSignature:
                await Send.UnauthorizedAsync(ct);
                return;

            case HandleLiveKitWebhookError.ConcurrentChange:
                await Send.ResultAsync(TypedResults.StatusCode(StatusCodes.Status500InternalServerError));
                return;

            default:
                throw new InvalidOperationException($"Unexpected LiveKit webhook error: {result.Error}.");
        }
    }

    private static async Task<byte[]?> ReadBodyAsync(HttpRequest request, CancellationToken ct)
    {
        if (request.ContentLength > MaxBodyBytes)
        {
            return null;
        }

        using var buffer = new MemoryStream();
        var chunk = new byte[16 * 1024];
        int read;
        while ((read = await request.Body.ReadAsync(chunk, ct)) > 0)
        {
            if (buffer.Length + read > MaxBodyBytes)
            {
                return null;
            }

            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }
}
