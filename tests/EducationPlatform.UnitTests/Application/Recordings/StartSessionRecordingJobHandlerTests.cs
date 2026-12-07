using EducationPlatform.Application.Recordings.Jobs.StartSessionRecording;
using EducationPlatform.Application.Recordings.Models;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EducationPlatform.UnitTests.Application.Recordings;

/// <summary>Research R1, including the session completed while the egress was starting.</summary>
public sealed class StartSessionRecordingJobHandlerTests
{
    private readonly RecordingTestKit kit = new();
    private SessionRecording? added;

    public StartSessionRecordingJobHandlerTests()
    {
        kit.Recordings
            .Setup(repository => repository.AddAsync(It.IsAny<SessionRecording>(), It.IsAny<CancellationToken>()))
            .Callback<SessionRecording, CancellationToken>((recording, _) => added = recording)
            .Returns(Task.CompletedTask);
        kit.Recorder
            .Setup(recorder => recorder.StartAsync(It.IsAny<RecordingStartRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("EG_1");
    }

    [Fact]
    public async Task LiveSession_StartsTheEgressStoresTheRowAndTellsTheClassroom()
    {
        await CreateHandler().HandleAsync(new StartSessionRecordingJob(kit.SessionId), CancellationToken.None);

        Assert.NotNull(added);
        Assert.Equal(RecordingStatus.Recording, added.Status);
        Assert.Equal("EG_1", added.EgressId);
        Assert.Equal(kit.SessionId, added.CourseSessionId);
        Assert.Equal($"recordings/{kit.Course.Id:D}/{kit.SessionId:D}/{added.Id:D}/", added.StorageKeyPrefix);
        kit.Recorder.Verify(
            recorder => recorder.StartAsync(
                new RecordingStartRequest(added.Id, kit.ClassroomId, added.StorageKeyPrefix),
                It.IsAny<CancellationToken>()),
            Times.Once);
        kit.UnitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        kit.ClassroomNotifier.Verify(
            notifier => notifier.RecordingStateChangedAsync(kit.ClassroomId, true, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RecorderThrows_StoresAFailedRowWithoutRethrowing()
    {
        kit.Recorder
            .Setup(recorder => recorder.StartAsync(It.IsAny<RecordingStartRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("egress down"));

        await CreateHandler().HandleAsync(new StartSessionRecordingJob(kit.SessionId), CancellationToken.None);

        Assert.NotNull(added);
        Assert.Equal(RecordingStatus.Failed, added.Status);
        Assert.Null(added.EgressId);
        Assert.Equal("Egress could not start (HttpRequestException).", added.FailureReason);
        Assert.DoesNotContain("egress down", added.FailureReason);
        kit.UnitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        kit.ClassroomNotifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SessionAlreadyHasARecording_DoesNothing()
    {
        kit.Recordings
            .Setup(repository => repository.GetBySessionIdAsync(kit.SessionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(kit.NewRecording());

        await CreateHandler().HandleAsync(new StartSessionRecordingJob(kit.SessionId), CancellationToken.None);

        AssertNothingDone();
    }

    [Theory]
    [InlineData(CourseSessionStatus.Completed, true)]
    [InlineData(CourseSessionStatus.Cancelled, true)]
    [InlineData(CourseSessionStatus.Live, false)]
    public async Task SessionNotLiveOrWithoutClassroom_DoesNothing(CourseSessionStatus status, bool withClassroom)
    {
        kit.SetSession(status, withClassroom);

        await CreateHandler().HandleAsync(new StartSessionRecordingJob(kit.SessionId), CancellationToken.None);

        AssertNothingDone();
    }

    [Fact]
    public async Task UnknownSession_DoesNothing()
    {
        await CreateHandler().HandleAsync(new StartSessionRecordingJob(Guid.NewGuid()), CancellationToken.None);

        AssertNothingDone();
    }

    [Fact]
    public async Task SessionCompletedWhileStarting_StopsTheEgressAndStoresProcessing()
    {
        kit.Recordings
            .SetupSequence(repository => repository.GetSessionInfoAsync(kit.SessionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RecordingSessionInfo(kit.SessionId, kit.Course.Id, CourseSessionStatus.Live, kit.ClassroomId))
            .ReturnsAsync(new RecordingSessionInfo(kit.SessionId, kit.Course.Id, CourseSessionStatus.Completed, kit.ClassroomId));

        await CreateHandler().HandleAsync(new StartSessionRecordingJob(kit.SessionId), CancellationToken.None);

        Assert.NotNull(added);
        Assert.Equal(RecordingStatus.Processing, added.Status);
        kit.Recorder.Verify(recorder => recorder.StopAsync("EG_1", It.IsAny<CancellationToken>()), Times.Once);
        kit.UnitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        kit.ClassroomNotifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SaveFails_StopsTheEgressAndRethrows()
    {
        kit.UnitOfWork
            .Setup(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("database down"));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateHandler().HandleAsync(new StartSessionRecordingJob(kit.SessionId), CancellationToken.None));

        kit.Recorder.Verify(recorder => recorder.StopAsync("EG_1", It.IsAny<CancellationToken>()), Times.Once);
        kit.ClassroomNotifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SaveFailsAfterTheSessionEnded_StopsTheEgressOnlyOnce()
    {
        kit.Recordings
            .SetupSequence(repository => repository.GetSessionInfoAsync(kit.SessionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RecordingSessionInfo(kit.SessionId, kit.Course.Id, CourseSessionStatus.Live, kit.ClassroomId))
            .ReturnsAsync(new RecordingSessionInfo(kit.SessionId, kit.Course.Id, CourseSessionStatus.Completed, kit.ClassroomId));
        kit.UnitOfWork
            .Setup(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("database down"));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateHandler().HandleAsync(new StartSessionRecordingJob(kit.SessionId), CancellationToken.None));

        kit.Recorder.Verify(recorder => recorder.StopAsync("EG_1", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task NotifierThrows_StillSucceeds()
    {
        kit.ClassroomNotifier
            .Setup(notifier => notifier.RecordingStateChangedAsync(It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("hub down"));

        await CreateHandler().HandleAsync(new StartSessionRecordingJob(kit.SessionId), CancellationToken.None);

        Assert.NotNull(added);
    }

    private void AssertNothingDone()
    {
        Assert.Null(added);
        kit.Recorder.VerifyNoOtherCalls();
        kit.UnitOfWork.VerifyNoOtherCalls();
    }

    private StartSessionRecordingJobHandler CreateHandler() =>
        new(
            kit.Recordings.Object,
            kit.Recorder.Object,
            kit.ClassroomNotifier.Object,
            kit.UnitOfWork.Object,
            kit.Time.Object,
            NullLogger<StartSessionRecordingJobHandler>.Instance);
}
