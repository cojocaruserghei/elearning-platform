using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.UnitTests.Domain.Entities;

public sealed class SessionRecordingTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid SessionId = Guid.NewGuid();
    private static readonly Guid RecordingId = Guid.NewGuid();
    private const string Prefix = "recordings/c/s/r/";

    [Fact]
    public void Start_ValidInput_IsRecording()
    {
        var recording = Start();

        Assert.Equal(RecordingId, recording.Id);
        Assert.Equal(SessionId, recording.CourseSessionId);
        Assert.Equal("EG_1", recording.EgressId);
        Assert.Equal(RecordingStatus.Recording, recording.Status);
        Assert.Equal(Prefix, recording.StorageKeyPrefix);
        Assert.Equal(Now, recording.StartedAt);
        Assert.Null(recording.EndedAt);
        Assert.Null(recording.PlaylistKey);
        Assert.False(recording.IsFinished);
    }

    [Fact]
    public void Start_EmptySessionId_Throws() =>
        Assert.Throws<ArgumentException>(() => SessionRecording.Start(Guid.Empty, RecordingId, Prefix, "EG_1", Now));

    [Fact]
    public void Start_EmptyRecordingId_Throws() =>
        Assert.Throws<ArgumentException>(() => SessionRecording.Start(SessionId, Guid.Empty, Prefix, "EG_1", Now));

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Start_EmptyEgressId_Throws(string egressId) =>
        Assert.Throws<ArgumentException>(() => SessionRecording.Start(SessionId, RecordingId, Prefix, egressId, Now));

    [Fact]
    public void Start_EgressIdTooLong_Throws() =>
        Assert.Throws<ArgumentException>(() => SessionRecording.Start(
            SessionId,
            RecordingId,
            Prefix,
            new string('e', SessionRecording.MaxEgressIdLength + 1),
            Now));

    [Theory]
    [InlineData("")]
    [InlineData("recordings/no-slash")]
    public void Start_BadPrefix_Throws(string prefix) =>
        Assert.Throws<ArgumentException>(() => SessionRecording.Start(SessionId, RecordingId, prefix, "EG_1", Now));

    [Fact]
    public void Start_PrefixTooLong_Throws() =>
        Assert.Throws<ArgumentException>(() => SessionRecording.Start(
            SessionId,
            RecordingId,
            new string('p', SessionRecording.MaxStorageKeyPrefixLength) + "/",
            "EG_1",
            Now));

    [Fact]
    public void StartFailed_IsFailedWithReasonAndEnd()
    {
        var recording = SessionRecording.StartFailed(SessionId, RecordingId, Prefix, "  egress down  ", Now);

        Assert.Equal(RecordingStatus.Failed, recording.Status);
        Assert.Null(recording.EgressId);
        Assert.Equal("egress down", recording.FailureReason);
        Assert.Equal(Now, recording.StartedAt);
        Assert.Equal(Now, recording.EndedAt);
        Assert.True(recording.IsFinished);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void StartFailed_NoReason_UsesDefault(string? reason)
    {
        var recording = SessionRecording.StartFailed(SessionId, RecordingId, Prefix, reason, Now);

        Assert.False(string.IsNullOrWhiteSpace(recording.FailureReason));
    }

    [Fact]
    public void StartFailed_LongReason_IsCutNotRefused()
    {
        var recording = SessionRecording.StartFailed(SessionId, RecordingId, Prefix, new string('x', 900), Now);

        Assert.Equal(SessionRecording.MaxFailureReasonLength, recording.FailureReason!.Length);
    }

    [Fact]
    public void CorrectStartTime_WhileRecording_Moves()
    {
        var recording = Start();

        recording.CorrectStartTime(Now.AddSeconds(4));

        Assert.Equal(Now.AddSeconds(4), recording.StartedAt);
    }

    [Fact]
    public void CorrectStartTime_WhenReady_MovesWithinTheEnd()
    {
        var recording = Ready();

        recording.CorrectStartTime(Now.AddSeconds(2));

        Assert.Equal(Now.AddSeconds(2), recording.StartedAt);
    }

    [Fact]
    public void CorrectStartTime_AfterTheEnd_Throws()
    {
        var recording = Ready();

        Assert.Throws<ArgumentOutOfRangeException>(() => recording.CorrectStartTime(Now.AddHours(2)));
    }

    [Fact]
    public void CorrectStartTime_WhenFailed_Throws()
    {
        var recording = Start();
        recording.Fail("x", Now.AddMinutes(1));

        Assert.Throws<InvalidOperationException>(() => recording.CorrectStartTime(Now));
    }

    [Fact]
    public void MarkProcessing_FromRecording_IsProcessing()
    {
        var recording = Start();

        recording.MarkProcessing();

        Assert.Equal(RecordingStatus.Processing, recording.Status);
        Assert.False(recording.IsFinished);
    }

    [Fact]
    public void MarkProcessing_Twice_IsNoOp()
    {
        var recording = Start();
        recording.MarkProcessing();

        recording.MarkProcessing();

        Assert.Equal(RecordingStatus.Processing, recording.Status);
    }

    [Fact]
    public void MarkProcessing_WhenReady_Throws() =>
        Assert.Throws<InvalidOperationException>(() => Ready().MarkProcessing());

    [Fact]
    public void Complete_FromProcessing_IsReady()
    {
        var recording = Start();
        recording.MarkProcessing();

        recording.Complete(Prefix + "playlist.m3u8", 3600, 1_000_000, Now.AddHours(1));

        Assert.Equal(RecordingStatus.Ready, recording.Status);
        Assert.Equal(Prefix + "playlist.m3u8", recording.PlaylistKey);
        Assert.Equal(3600, recording.DurationSeconds);
        Assert.Equal(1_000_000, recording.SizeBytes);
        Assert.Equal(Now.AddHours(1), recording.EndedAt);
        Assert.True(recording.IsFinished);
    }

    [Fact]
    public void Complete_FromRecording_IsReady()
    {
        var recording = Start();

        recording.Complete(Prefix + "playlist.m3u8", 10, 10, Now.AddSeconds(10));

        Assert.Equal(RecordingStatus.Ready, recording.Status);
    }

    [Fact]
    public void Complete_KeyOutsidePrefix_Throws() =>
        Assert.Throws<ArgumentException>(() => Start().Complete("other/playlist.m3u8", 1, 1, Now.AddSeconds(1)));

    [Fact]
    public void Complete_KeyTooLong_Throws() =>
        Assert.Throws<ArgumentException>(() => Start().Complete(
            Prefix + new string('k', SessionRecording.MaxPlaylistKeyLength),
            1,
            1,
            Now.AddSeconds(1)));

    [Fact]
    public void Complete_NegativeDuration_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Start().Complete(Prefix + "p.m3u8", -1, 1, Now.AddSeconds(1)));

    [Fact]
    public void Complete_NegativeSize_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Start().Complete(Prefix + "p.m3u8", 1, -1, Now.AddSeconds(1)));

    [Fact]
    public void Complete_EndBeforeStart_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Start().Complete(Prefix + "p.m3u8", 1, 1, Now.AddSeconds(-1)));

    [Fact]
    public void Complete_WhenFailed_Throws()
    {
        var recording = Start();
        recording.Fail("x", Now.AddMinutes(1));

        Assert.Throws<InvalidOperationException>(() => recording.Complete(Prefix + "p.m3u8", 1, 1, Now.AddMinutes(2)));
    }

    [Fact]
    public void Fail_FromProcessing_IsFailed()
    {
        var recording = Start();
        recording.MarkProcessing();

        recording.Fail("  aborted  ", Now.AddMinutes(5));

        Assert.Equal(RecordingStatus.Failed, recording.Status);
        Assert.Equal("aborted", recording.FailureReason);
        Assert.Equal(Now.AddMinutes(5), recording.EndedAt);
    }

    [Fact]
    public void Fail_EndBeforeStart_UsesTheStart()
    {
        var recording = Start();

        recording.Fail("x", Now.AddMinutes(-5));

        Assert.Equal(Now, recording.EndedAt);
    }

    [Fact]
    public void Fail_WhenReady_Throws() =>
        Assert.Throws<InvalidOperationException>(() => Ready().Fail("x", Now.AddHours(2)));

    [Fact]
    public void Delete_WhenReady_IsDeleted()
    {
        var recording = Ready();

        recording.Delete(Now.AddDays(1));

        Assert.Equal(RecordingStatus.Deleted, recording.Status);
        Assert.Equal(Now.AddDays(1), recording.DeletedAt);
        Assert.True(recording.IsFinished);
    }

    [Fact]
    public void Delete_WhenFailed_IsDeleted()
    {
        var recording = SessionRecording.StartFailed(SessionId, RecordingId, Prefix, "x", Now);

        recording.Delete(Now.AddDays(1));

        Assert.Equal(RecordingStatus.Deleted, recording.Status);
    }

    [Fact]
    public void Delete_WhileRecording_Throws() =>
        Assert.Throws<InvalidOperationException>(() => Start().Delete(Now));

    [Fact]
    public void Delete_WhileProcessing_Throws()
    {
        var recording = Start();
        recording.MarkProcessing();

        Assert.Throws<InvalidOperationException>(() => recording.Delete(Now));
    }

    [Fact]
    public void Delete_Twice_Throws()
    {
        var recording = Ready();
        recording.Delete(Now);

        Assert.Throws<InvalidOperationException>(() => recording.Delete(Now));
    }

    private static SessionRecording Start() => SessionRecording.Start(SessionId, RecordingId, Prefix, "EG_1", Now);

    private static SessionRecording Ready()
    {
        var recording = Start();
        recording.Complete(Prefix + "playlist.m3u8", 3600, 100, Now.AddHours(1));
        return recording;
    }
}
