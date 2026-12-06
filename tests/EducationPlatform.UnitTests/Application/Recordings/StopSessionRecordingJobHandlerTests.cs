using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Recordings.Jobs.StopSessionRecording;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Recordings;

/// <summary>Research R2.</summary>
public sealed class StopSessionRecordingJobHandlerTests
{
    private readonly RecordingTestKit kit = new();

    [Fact]
    public async Task RecordingRow_StopsTheEgressAndMarksProcessing()
    {
        var recording = ArrangeRecording();
        kit.Recorder.Setup(recorder => recorder.StopAsync("EG_1", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await CreateHandler().HandleAsync(new StopSessionRecordingJob(kit.SessionId), CancellationToken.None);

        Assert.Equal(RecordingStatus.Processing, recording.Status);
        kit.UnitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        kit.ClassroomNotifier.Verify(
            notifier => notifier.RecordingStateChangedAsync(kit.ClassroomId, false, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EgressUnknownToLiveKit_LeavesTheRow()
    {
        var recording = ArrangeRecording();
        kit.Recorder.Setup(recorder => recorder.StopAsync("EG_1", It.IsAny<CancellationToken>())).ReturnsAsync(false);

        await CreateHandler().HandleAsync(new StopSessionRecordingJob(kit.SessionId), CancellationToken.None);

        Assert.Equal(RecordingStatus.Recording, recording.Status);
        kit.UnitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task NoRecording_IsANoOp()
    {
        await CreateHandler().HandleAsync(new StopSessionRecordingJob(kit.SessionId), CancellationToken.None);

        kit.Recorder.VerifyNoOtherCalls();
        kit.UnitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task AlreadyProcessing_IsANoOp()
    {
        var recording = ArrangeRecording();
        recording.MarkProcessing();

        await CreateHandler().HandleAsync(new StopSessionRecordingJob(kit.SessionId), CancellationToken.None);

        kit.Recorder.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SaveConflicts_LeavesTheWebhooksResult()
    {
        ArrangeRecording();
        kit.Recorder.Setup(recorder => recorder.StopAsync("EG_1", It.IsAny<CancellationToken>())).ReturnsAsync(true);
        kit.UnitOfWork
            .Setup(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyConflictException(new InvalidOperationException()));

        await CreateHandler().HandleAsync(new StopSessionRecordingJob(kit.SessionId), CancellationToken.None);

        kit.ClassroomNotifier.VerifyNoOtherCalls();
    }

    private EducationPlatform.Domain.Entities.SessionRecording ArrangeRecording()
    {
        var recording = kit.NewRecording();
        kit.Recordings
            .Setup(repository => repository.GetBySessionIdAsync(kit.SessionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(recording);
        return recording;
    }

    private StopSessionRecordingJobHandler CreateHandler() =>
        new(kit.Recordings.Object, kit.Recorder.Object, kit.CreateApplier(), kit.UnitOfWork.Object);
}
