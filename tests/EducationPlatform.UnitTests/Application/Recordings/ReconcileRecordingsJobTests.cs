using EducationPlatform.Application.Recordings.Jobs;
using EducationPlatform.Application.Recordings.Models;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;
using static EducationPlatform.UnitTests.Application.Recordings.RecordingTestKit;

namespace EducationPlatform.UnitTests.Application.Recordings;

/// <summary>Research R4.</summary>
public sealed class ReconcileRecordingsJobTests
{
    private readonly RecordingTestKit kit = new();

    [Fact]
    public async Task RecordingWhileTheSessionIsLive_IsNotChecked()
    {
        ArrangeOpen(kit.NewRecording());

        await CreateJob().RunAsync(CancellationToken.None);

        kit.Recorder.VerifyNoOtherCalls();
        kit.UnitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ProcessingForLessThanTenMinutesWhileLive_IsNotChecked()
    {
        var recording = kit.NewRecording(startedAt: Now.AddMinutes(-5));
        recording.MarkProcessing();
        ArrangeOpen(recording);

        await CreateJob().RunAsync(CancellationToken.None);

        kit.Recorder.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SessionEndedAndEgressEnded_AppliesTheResult()
    {
        kit.SetSession(CourseSessionStatus.Completed);
        var recording = kit.NewRecording();
        ArrangeOpen(recording);
        kit.PlaylistReturns("#EXTM3U\n");
        kit.Recorder
            .Setup(recorder => recorder.GetStatusAsync("EG_1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Ended(EgressState.Complete) with { Kind = EgressKind.Status });

        await CreateJob().RunAsync(CancellationToken.None);

        Assert.Equal(RecordingStatus.Ready, recording.Status);
        kit.UnitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EgressUnknownToLiveKit_Fails()
    {
        kit.SetSession(CourseSessionStatus.Completed);
        var recording = kit.NewRecording();
        ArrangeOpen(recording);

        await CreateJob().RunAsync(CancellationToken.None);

        Assert.Equal(RecordingStatus.Failed, recording.Status);
        Assert.Equal(ReconcileRecordingsJob.NoResultReason, recording.FailureReason);
        kit.UnitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EgressStillEnding_WaitsForTheNextRun()
    {
        kit.SetSession(CourseSessionStatus.Completed);
        var recording = kit.NewRecording();
        recording.MarkProcessing();
        ArrangeOpen(recording);
        kit.Recorder
            .Setup(recorder => recorder.GetStatusAsync("EG_1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LiveKitEgressEvent(EgressKind.Status, "EG_1", EgressState.Ending));

        await CreateJob().RunAsync(CancellationToken.None);

        Assert.Equal(RecordingStatus.Processing, recording.Status);
        kit.UnitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ProcessingForADay_Fails()
    {
        var recording = kit.NewRecording(startedAt: Now - ReconcileRecordingsJob.GiveUpAfter);
        recording.MarkProcessing();
        ArrangeOpen(recording);
        kit.Recorder
            .Setup(recorder => recorder.GetStatusAsync("EG_1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LiveKitEgressEvent(EgressKind.Status, "EG_1", EgressState.Ending));

        await CreateJob().RunAsync(CancellationToken.None);

        Assert.Equal(RecordingStatus.Failed, recording.Status);
    }

    [Fact]
    public async Task NothingOpen_SavesNothing()
    {
        ArrangeOpen();

        await CreateJob().RunAsync(CancellationToken.None);

        kit.UnitOfWork.VerifyNoOtherCalls();
    }

    private void ArrangeOpen(params SessionRecording[] open) =>
        kit.Recordings
            .Setup(repository => repository.GetOpenAsync(ReconcileRecordingsJob.BatchSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync(open);

    private ReconcileRecordingsJob CreateJob() =>
        new(kit.Recordings.Object, kit.Recorder.Object, kit.CreateApplier(), kit.UnitOfWork.Object, kit.Time.Object);
}
