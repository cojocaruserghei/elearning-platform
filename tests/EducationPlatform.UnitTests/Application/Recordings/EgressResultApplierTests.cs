using EducationPlatform.Application.Notifications;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Application.Recordings.Models;
using EducationPlatform.Application.Recordings.Services;
using EducationPlatform.Domain.Enums;
using Moq;
using static EducationPlatform.UnitTests.Application.Recordings.RecordingTestKit;

namespace EducationPlatform.UnitTests.Application.Recordings;

/// <summary>Every row of contracts/livekit-webhook.md.</summary>
public sealed class EgressResultApplierTests
{
    private readonly RecordingTestKit kit = new();

    [Fact]
    public async Task Started_CorrectsTheStartTime()
    {
        var recording = kit.NewRecording();
        var egressStart = Now.AddMinutes(-59);

        var changed = await kit.CreateApplier().ApplyAsync(
            recording,
            new LiveKitEgressEvent(EgressKind.Started, "EG_1", EgressState.Active, egressStart),
            CancellationToken.None);

        Assert.True(changed);
        Assert.Equal(egressStart, recording.StartedAt);
        Assert.Equal(RecordingStatus.Recording, recording.Status);
    }

    [Fact]
    public async Task UpdatedEnding_MarksProcessing()
    {
        var recording = kit.NewRecording();

        var changed = await kit.CreateApplier().ApplyAsync(
            recording,
            new LiveKitEgressEvent(EgressKind.Updated, "EG_1", EgressState.Ending),
            CancellationToken.None);

        Assert.True(changed);
        Assert.Equal(RecordingStatus.Processing, recording.Status);
    }

    [Fact]
    public async Task UpdatedActiveWithTheSameStart_ChangesNothing()
    {
        var recording = kit.NewRecording();

        var changed = await kit.CreateApplier().ApplyAsync(
            recording,
            new LiveKitEgressEvent(EgressKind.Updated, "EG_1", EgressState.Active, recording.StartedAt),
            CancellationToken.None);

        Assert.False(changed);
    }

    [Theory]
    [InlineData(EgressState.Complete)]
    [InlineData(EgressState.LimitReached)]
    public async Task EndedWithVideo_CompletesAndNotifiesReaders(EgressState status)
    {
        var recording = kit.NewRecording();
        kit.PlaylistReturns("#EXTM3U\n");

        var changed = await kit.CreateApplier().ApplyAsync(recording, Ended(status), CancellationToken.None);

        Assert.True(changed);
        Assert.Equal(RecordingStatus.Ready, recording.Status);
        Assert.Equal(recording.StorageKeyPrefix + "playlist.m3u8", recording.PlaylistKey);
        Assert.Equal(1_000_000, recording.SizeBytes);
        kit.Publisher.Verify(
            publisher => publisher.PublishAsync(
                It.Is<NotificationRequest>(request =>
                    request.Type == NotificationType.RecordingAvailable
                    && request.RecipientIds.Count == 2
                    && request.RecipientIds.Contains(kit.StudentId)
                    && request.RecipientIds.Contains(kit.TeacherId)
                    && ((RecordingAvailablePayload)request.Payload).RecordingId == recording.Id),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(3_600_400_000_000L, 3600)]
    [InlineData(3_600_500_000_000L, 3601)]
    [InlineData(0L, 0)]
    public async Task Complete_RoundsTheDurationFromNanoseconds(long nanoseconds, int seconds)
    {
        var recording = kit.NewRecording();
        kit.PlaylistReturns("#EXTM3U\n");

        await kit.CreateApplier().ApplyAsync(
            recording,
            Ended(EgressState.Complete, durationNs: nanoseconds),
            CancellationToken.None);

        Assert.Equal(seconds, recording.DurationSeconds);
    }

    [Fact]
    public async Task Complete_PlaylistNameIsAFullKey_UsesItWhenUnderThePrefix()
    {
        var recording = kit.NewRecording();
        kit.PlaylistReturns("#EXTM3U\n");

        await kit.CreateApplier().ApplyAsync(
            recording,
            Ended(EgressState.Complete, playlist: recording.StorageKeyPrefix + "playlist.m3u8"),
            CancellationToken.None);

        Assert.Equal(recording.StorageKeyPrefix + "playlist.m3u8", recording.PlaylistKey);
    }

    [Theory]
    [InlineData("other/playlist.m3u8")]
    [InlineData("../playlist.m3u8")]
    [InlineData("")]
    [InlineData(null)]
    public async Task Complete_PlaylistOutsideThePrefix_Fails(string? playlist)
    {
        var recording = kit.NewRecording();

        await kit.CreateApplier().ApplyAsync(
            recording,
            Ended(EgressState.Complete, playlist: playlist),
            CancellationToken.None);

        Assert.Equal(RecordingStatus.Failed, recording.Status);
        Assert.Equal(EgressResultApplier.NoVideoReason, recording.FailureReason);
        kit.Publisher.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Complete_StartTimeFromTheProgramDateTime()
    {
        var recording = kit.NewRecording();
        var firstFrame = Now.AddMinutes(-58);
        kit.PlaylistReturns($"#EXTM3U\n#EXT-X-PROGRAM-DATE-TIME:{firstFrame:yyyy-MM-ddTHH:mm:ss.fffzzz}\n#EXTINF:6.000,\nplaylist_00000.ts\n");

        await kit.CreateApplier().ApplyAsync(
            recording,
            Ended(EgressState.Complete, startedAt: Now.AddMinutes(-59)),
            CancellationToken.None);

        Assert.Equal(firstFrame, recording.StartedAt);
    }

    [Fact]
    public async Task Complete_PlaylistCannotBeRead_UsesTheEgressStartTime()
    {
        var recording = kit.NewRecording();
        var egressStart = Now.AddMinutes(-59);
        kit.Storage
            .Setup(storage => storage.OpenReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("down"));

        await kit.CreateApplier().ApplyAsync(
            recording,
            Ended(EgressState.Complete, startedAt: egressStart),
            CancellationToken.None);

        Assert.Equal(RecordingStatus.Ready, recording.Status);
        Assert.Equal(egressStart, recording.StartedAt);
    }

    [Fact]
    public async Task LimitReachedWithoutSegments_Fails()
    {
        var recording = kit.NewRecording();

        await kit.CreateApplier().ApplyAsync(
            recording,
            Ended(EgressState.LimitReached, segments: 0),
            CancellationToken.None);

        Assert.Equal(RecordingStatus.Failed, recording.Status);
        Assert.Equal(EgressResultApplier.NoVideoReason, recording.FailureReason);
    }

    [Theory]
    [InlineData(EgressState.Failed)]
    [InlineData(EgressState.Aborted)]
    public async Task EndedWithoutSuccess_FailsWithTheEgressError(EgressState status)
    {
        var recording = kit.NewRecording();

        await kit.CreateApplier().ApplyAsync(
            recording,
            Ended(status, error: "Chrome crashed"),
            CancellationToken.None);

        Assert.Equal(RecordingStatus.Failed, recording.Status);
        Assert.Equal("Chrome crashed", recording.FailureReason);
        kit.Publisher.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(EgressState.Failed)]
    [InlineData(EgressState.Complete)]
    public async Task FinishedRecording_IsNeverChanged(EgressState first)
    {
        var recording = kit.NewRecording();
        kit.PlaylistReturns("#EXTM3U\n");
        await kit.CreateApplier().ApplyAsync(recording, Ended(first), CancellationToken.None);
        var status = recording.Status;

        var changed = await kit.CreateApplier().ApplyAsync(
            recording,
            Ended(first == EgressState.Failed ? EgressState.Complete : EgressState.Failed),
            CancellationToken.None);

        Assert.False(changed);
        Assert.Equal(status, recording.Status);
    }

    [Fact]
    public async Task NotifyState_RecordingStopped_TellsTheClassroom()
    {
        var recording = kit.NewRecording();
        recording.MarkProcessing();

        await kit.CreateApplier().NotifyStateAsync(recording, RecordingStatus.Recording, CancellationToken.None);

        kit.ClassroomNotifier.Verify(
            notifier => notifier.RecordingStateChangedAsync(kit.ClassroomId, false, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task NotifyState_NoChange_SendsNothing()
    {
        var recording = kit.NewRecording();
        recording.MarkProcessing();

        await kit.CreateApplier().NotifyStateAsync(recording, RecordingStatus.Processing, CancellationToken.None);

        kit.ClassroomNotifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task NotifyState_NotifierThrows_IsSwallowed()
    {
        var recording = kit.NewRecording();
        recording.MarkProcessing();
        kit.ClassroomNotifier
            .Setup(notifier => notifier.RecordingStateChangedAsync(It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("hub down"));

        await kit.CreateApplier().NotifyStateAsync(recording, RecordingStatus.Recording, CancellationToken.None);
    }
}
