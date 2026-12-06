using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Recordings.Interfaces;
using EducationPlatform.Application.Recordings.Models;
using EducationPlatform.Application.Recordings.UseCases.Commands.HandleLiveKitWebhook;
using EducationPlatform.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EducationPlatform.UnitTests.Application.Recordings;

/// <summary>contracts/livekit-webhook.md.</summary>
public sealed class HandleLiveKitWebhookCommandHandlerTests
{
    private static readonly byte[] Body = [1, 2, 3];

    private readonly RecordingTestKit kit = new();
    private readonly Mock<ILiveKitWebhookVerifier> verifier = new();

    [Fact]
    public async Task VerificationFails_ReturnsInvalidSignature()
    {
        verifier.Setup(x => x.Verify(Body, "bad")).Returns((LiveKitEgressEvent?)null);

        var result = await Handle("bad");

        Assert.Equal(HandleLiveKitWebhookError.InvalidSignature, result.Error);
        kit.Recordings.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task NotAnEgressEvent_SucceedsWithoutChanges()
    {
        verifier.Setup(x => x.Verify(Body, "jwt")).Returns(LiveKitEgressEvent.NotEgress);

        var result = await Handle("jwt");

        Assert.True(result.Succeeded);
        kit.Recordings.VerifyNoOtherCalls();
        kit.UnitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UnknownEgress_SucceedsWithoutChanges()
    {
        verifier
            .Setup(x => x.Verify(Body, "jwt"))
            .Returns(new LiveKitEgressEvent(EgressKind.Updated, "EG_X", EgressState.Ending));

        var result = await Handle("jwt");

        Assert.True(result.Succeeded);
        kit.UnitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task EndingEvent_MarksProcessingSavesAndNotifies()
    {
        var recording = ArrangeRecording();

        var result = await Handle("jwt");

        Assert.True(result.Succeeded);
        Assert.Equal(RecordingStatus.Processing, recording.Status);
        kit.UnitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        kit.ClassroomNotifier.Verify(
            notifier => notifier.RecordingStateChangedAsync(kit.ClassroomId, false, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task SaveConflicts_ReturnsConcurrentChange()
    {
        ArrangeRecording();
        kit.UnitOfWork
            .Setup(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyConflictException(new InvalidOperationException()));

        var result = await Handle("jwt");

        Assert.Equal(HandleLiveKitWebhookError.ConcurrentChange, result.Error);
        kit.ClassroomNotifier.VerifyNoOtherCalls();
    }

    private EducationPlatform.Domain.Entities.SessionRecording ArrangeRecording()
    {
        var recording = kit.NewRecording();
        verifier
            .Setup(x => x.Verify(Body, "jwt"))
            .Returns(new LiveKitEgressEvent(EgressKind.Updated, "EG_1", EgressState.Ending));
        kit.Recordings
            .Setup(repository => repository.GetByEgressIdAsync("EG_1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(recording);
        return recording;
    }

    private Task<HandleLiveKitWebhookResult> Handle(string authorization) =>
        new HandleLiveKitWebhookCommandHandler(
                verifier.Object,
                kit.Recordings.Object,
                kit.CreateApplier(),
                kit.UnitOfWork.Object,
                NullLogger<HandleLiveKitWebhookCommandHandler>.Instance)
            .Handle(new HandleLiveKitWebhookCommand(Body, authorization), CancellationToken.None);
}
