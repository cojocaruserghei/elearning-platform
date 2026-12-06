using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Recordings.Interfaces;
using EducationPlatform.Application.Recordings.Models;
using EducationPlatform.Application.Recordings.Services;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Application.Recordings.UseCases.Commands.HandleLiveKitWebhook;

/// <summary>
/// Verifies a LiveKit webhook and applies egress events to their recording (FR-004, research R3). Other
/// events, unknown egresses and finished recordings succeed without changes. The body and token are never
/// logged.
/// </summary>
public sealed class HandleLiveKitWebhookCommandHandler(
    ILiveKitWebhookVerifier verifier,
    ISessionRecordingRepository recordings,
    EgressResultApplier applier,
    IUnitOfWork unitOfWork,
    ILogger<HandleLiveKitWebhookCommandHandler> logger)
    : IRequestHandler<HandleLiveKitWebhookCommand, HandleLiveKitWebhookResult>
{
    public async Task<HandleLiveKitWebhookResult> Handle(
        HandleLiveKitWebhookCommand request,
        CancellationToken cancellationToken)
    {
        var egress = verifier.Verify(request.Body, request.Authorization);
        if (egress is null)
        {
            return HandleLiveKitWebhookResult.Failure(HandleLiveKitWebhookError.InvalidSignature);
        }

        if (egress.Kind == EgressKind.Other || string.IsNullOrEmpty(egress.EgressId))
        {
            return HandleLiveKitWebhookResult.Success();
        }

        var recording = await recordings.GetByEgressIdAsync(egress.EgressId, cancellationToken);
        if (recording is null)
        {
            RecordingLog.UnknownEgress(logger);
            return HandleLiveKitWebhookResult.Success();
        }

        var before = recording.Status;
        if (!await applier.ApplyAsync(recording, egress, cancellationToken))
        {
            return HandleLiveKitWebhookResult.Success();
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return HandleLiveKitWebhookResult.Failure(HandleLiveKitWebhookError.ConcurrentChange);
        }

        await applier.NotifyStateAsync(recording, before, cancellationToken);

        return HandleLiveKitWebhookResult.Success();
    }
}
