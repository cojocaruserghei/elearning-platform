using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.Recordings.Interfaces;
using EducationPlatform.Application.Recordings.Models;
using EducationPlatform.Application.Recordings.Services;
using EducationPlatform.Application.Recordings.UseCases.Queries.GetCourseRecordings;
using EducationPlatform.Application.Recordings.UseCases.Queries.GetRecording;
using EducationPlatform.Application.Recordings.UseCases.Queries.GetRecordingChat;
using EducationPlatform.Application.Recordings.UseCases.Queries.GetRecordingPlayback;
using EducationPlatform.Application.Recordings.UseCases.Queries.GetRecordingPlaylist;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.Courses.Materials;
using Moq;

namespace EducationPlatform.UnitTests.Application.Recordings;

/// <summary>contracts/recordings-api.md reader queries, with every Error value (research R10).</summary>
public sealed class RecordingQueryHandlerTests
{
    private static readonly DateTimeOffset Now = ContentTestKit.Now;

    private ContentTestKit kit = new();
    private readonly Mock<ISessionRecordingRepository> recordings = new();
    private readonly Mock<IClassroomMessageRepository> messages = new();
    private readonly Mock<IPlaybackTokenSigner> signer = new();
    private readonly Mock<IFileStorage> storage = new();
    private readonly Guid sessionId = Guid.NewGuid();
    private readonly Guid classroomId = Guid.NewGuid();
    private readonly RecordingOptions options = new() { PlaybackLinkLifetime = TimeSpan.FromMinutes(10) };

    // GetCourseRecordings

    [Theory]
    [InlineData("Teacher", true, null)]
    [InlineData("Admin", false, null)]
    [InlineData("Student", false, EnrollmentStatus.Active)]
    public async Task CourseRecordings_Reader_ListsThem(string role, bool owner, EnrollmentStatus? enrollment)
    {
        UseCaller(role, owner, enrollment);
        RecordingListItem[] items = [new(Guid.NewGuid(), sessionId, "Week 1", RecordingStatus.Ready, Now, Now, 60)];
        recordings.Setup(x => x.ListByCourseAsync(kit.Course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(items);

        var result = await new GetCourseRecordingsQueryHandler(kit.Access, recordings.Object)
            .Handle(new GetCourseRecordingsQuery(kit.Course.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(items, result.Recordings);
    }

    [Theory]
    [InlineData("Teacher", false, null)]
    [InlineData("Student", false, null)]
    [InlineData("Student", false, EnrollmentStatus.Withdrawn)]
    public async Task CourseRecordings_NotAReader_ReturnsNotFound(string role, bool owner, EnrollmentStatus? enrollment)
    {
        UseCaller(role, owner, enrollment);

        var result = await new GetCourseRecordingsQueryHandler(kit.Access, recordings.Object)
            .Handle(new GetCourseRecordingsQuery(kit.Course.Id), CancellationToken.None);

        Assert.Equal(GetCourseRecordingsError.NotFound, result.Error);
        recordings.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CourseRecordings_MissingCourse_ReturnsNotFound()
    {
        var result = await new GetCourseRecordingsQueryHandler(kit.Access, recordings.Object)
            .Handle(new GetCourseRecordingsQuery(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(GetCourseRecordingsError.NotFound, result.Error);
    }

    // GetRecording

    [Fact]
    public async Task Recording_Reader_ReturnsItWithTheTitles()
    {
        var recording = ArrangeRecording(RecordingStatus.Ready);

        var result = await new GetRecordingQueryHandler(ReadAccess())
            .Handle(new GetRecordingQuery(recording.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(recording.Id, result.Recording!.Id);
        Assert.Equal("Week 1", result.Recording.SessionTitle);
        Assert.Equal(kit.Course.Id, result.CourseId);
        Assert.Equal("Chemistry", result.CourseTitle);
    }

    [Fact]
    public async Task Recording_Deleted_ReturnsNotFound()
    {
        var recording = ArrangeRecording(RecordingStatus.Deleted);

        var result = await new GetRecordingQueryHandler(ReadAccess())
            .Handle(new GetRecordingQuery(recording.Id), CancellationToken.None);

        Assert.Equal(GetRecordingError.NotFound, result.Error);
    }

    [Fact]
    public async Task Recording_NotAReader_ReturnsNotFound()
    {
        UseCaller("Student", false, null);
        var recording = ArrangeRecording(RecordingStatus.Ready);

        var result = await new GetRecordingQueryHandler(ReadAccess())
            .Handle(new GetRecordingQuery(recording.Id), CancellationToken.None);

        Assert.Equal(GetRecordingError.NotFound, result.Error);
    }

    [Fact]
    public async Task Recording_Missing_ReturnsNotFound()
    {
        var result = await new GetRecordingQueryHandler(ReadAccess())
            .Handle(new GetRecordingQuery(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(GetRecordingError.NotFound, result.Error);
    }

    // GetRecordingPlayback

    [Fact]
    public async Task Playback_Ready_SignsATokenForTheCallerThatExpiresWithinTheLinkLifetime()
    {
        var recording = ArrangeRecording(RecordingStatus.Ready);
        PlaybackToken? signed = null;
        signer.Setup(x => x.Sign(It.IsAny<PlaybackToken>())).Callback<PlaybackToken>(t => signed = t).Returns("tok");

        var result = await PlaybackHandler().Handle(new GetRecordingPlaybackQuery(recording.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal("tok", result.Token);
        Assert.Equal(recording.StartedAt, result.StartedAt);
        Assert.Equal(new PlaybackToken(recording.Id, kit.UserId, Now.AddMinutes(10)), signed);
        Assert.True(result.ExpiresAt <= Now + options.PlaybackLinkLifetime);
    }

    [Theory]
    [InlineData(RecordingStatus.Recording)]
    [InlineData(RecordingStatus.Processing)]
    [InlineData(RecordingStatus.Failed)]
    public async Task Playback_NotReady_ReturnsRecordingNotReady(RecordingStatus status)
    {
        var recording = ArrangeRecording(status);

        var result = await PlaybackHandler().Handle(new GetRecordingPlaybackQuery(recording.Id), CancellationToken.None);

        Assert.Equal(GetRecordingPlaybackError.RecordingNotReady, result.Error);
        signer.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(RecordingStatus.Deleted, true)]
    [InlineData(RecordingStatus.Ready, false)]
    public async Task Playback_DeletedOrNotAReader_ReturnsNotFound(RecordingStatus status, bool reader)
    {
        if (!reader)
        {
            UseCaller("Student", false, null);
        }

        var recording = ArrangeRecording(status);

        var result = await PlaybackHandler().Handle(new GetRecordingPlaybackQuery(recording.Id), CancellationToken.None);

        Assert.Equal(GetRecordingPlaybackError.NotFound, result.Error);
    }

    // GetRecordingPlaylist

    [Fact]
    public async Task Playlist_ValidToken_ReturnsTheRewrittenPlaylist()
    {
        var recording = ArrangeRecording(RecordingStatus.Ready);
        ArrangeToken(recording.Id, Now.AddMinutes(4));
        storage
            .Setup(x => x.OpenReadAsync(recording.PlaylistKey!, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new MemoryStream("#EXTM3U\nseg.ts\n"u8.ToArray()));
        storage
            .Setup(x => x.GetStreamUrl(recording.StorageKeyPrefix + "seg.ts", "video/mp2t", TimeSpan.FromMinutes(4)))
            .Returns(new SignedUrl(new Uri("http://storage.test/seg.ts?sig=1"), Now.AddMinutes(4)));

        var result = await PlaylistHandler().Handle(new GetRecordingPlaylistQuery(recording.Id, "tok"), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal("#EXTM3U\nhttp://storage.test/seg.ts?sig=1\n", result.Playlist);
    }

    [Fact]
    public async Task Playlist_BadToken_ReturnsInvalidToken()
    {
        var recording = ArrangeRecording(RecordingStatus.Ready);
        PlaybackToken ignored;
        signer.Setup(x => x.TryRead("bad", out ignored)).Returns(false);

        var result = await PlaylistHandler().Handle(new GetRecordingPlaylistQuery(recording.Id, "bad"), CancellationToken.None);

        Assert.Equal(GetRecordingPlaylistError.InvalidToken, result.Error);
    }

    [Fact]
    public async Task Playlist_TokenForAnotherRecording_ReturnsInvalidToken()
    {
        var recording = ArrangeRecording(RecordingStatus.Ready);
        ArrangeToken(Guid.NewGuid(), Now.AddMinutes(4));

        var result = await PlaylistHandler().Handle(new GetRecordingPlaylistQuery(recording.Id, "tok"), CancellationToken.None);

        Assert.Equal(GetRecordingPlaylistError.InvalidToken, result.Error);
    }

    [Fact]
    public async Task Playlist_ExpiredToken_ReturnsInvalidToken()
    {
        var recording = ArrangeRecording(RecordingStatus.Ready);
        ArrangeToken(recording.Id, Now);

        var result = await PlaylistHandler().Handle(new GetRecordingPlaylistQuery(recording.Id, "tok"), CancellationToken.None);

        Assert.Equal(GetRecordingPlaylistError.InvalidToken, result.Error);
    }

    [Fact]
    public async Task Playlist_NoLongerReady_ReturnsNotFound()
    {
        var recording = ArrangeRecording(RecordingStatus.Deleted);
        ArrangeToken(recording.Id, Now.AddMinutes(4));

        var result = await PlaylistHandler().Handle(new GetRecordingPlaylistQuery(recording.Id, "tok"), CancellationToken.None);

        Assert.Equal(GetRecordingPlaylistError.NotFound, result.Error);
    }

    [Fact]
    public async Task Playlist_MissingInStorage_ReturnsNotFound()
    {
        var recording = ArrangeRecording(RecordingStatus.Ready);
        ArrangeToken(recording.Id, Now.AddMinutes(4));
        storage
            .Setup(x => x.OpenReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new FileNotFoundException());

        var result = await PlaylistHandler().Handle(new GetRecordingPlaylistQuery(recording.Id, "tok"), CancellationToken.None);

        Assert.Equal(GetRecordingPlaylistError.NotFound, result.Error);
    }

    // GetRecordingChat

    [Fact]
    public async Task Chat_ReturnsOffsetsFromTheStartClampedAtZero()
    {
        var recording = ArrangeRecording(RecordingStatus.Processing);
        recordings
            .Setup(x => x.GetSessionInfoAsync(sessionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RecordingSessionInfo(sessionId, kit.Course.Id, CourseSessionStatus.Completed, classroomId));
        var early = ClassroomMessage.Create(classroomId, Guid.NewGuid(), "Ana", "Hi", recording.StartedAt.AddSeconds(-5));
        var later = ClassroomMessage.Create(classroomId, Guid.NewGuid(), "Sam", "Q", recording.StartedAt.AddMilliseconds(746_880));
        messages
            .Setup(x => x.GetForReplayAsync(classroomId, RecordingOptions.MaxChatMessages, It.IsAny<CancellationToken>()))
            .ReturnsAsync([early, later]);

        var result = await ChatHandler().Handle(new GetRecordingChatQuery(recording.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(recording.StartedAt, result.StartedAt);
        Assert.Equal([0L, 746_880L], result.Messages.Select(message => message.OffsetMs));
        Assert.Equal(["Ana", "Sam"], result.Messages.Select(message => message.SenderDisplayName));
    }

    [Fact]
    public async Task Chat_CapsAtTenThousandMessages()
    {
        Assert.Equal(10_000, RecordingOptions.MaxChatMessages);
        var recording = ArrangeRecording(RecordingStatus.Ready);
        recordings
            .Setup(x => x.GetSessionInfoAsync(sessionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RecordingSessionInfo(sessionId, kit.Course.Id, CourseSessionStatus.Completed, classroomId));
        messages
            .Setup(x => x.GetForReplayAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        await ChatHandler().Handle(new GetRecordingChatQuery(recording.Id), CancellationToken.None);

        messages.Verify(x => x.GetForReplayAsync(classroomId, 10_000, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Chat_NoClassroom_ReturnsNoMessages()
    {
        var recording = ArrangeRecording(RecordingStatus.Failed);

        var result = await ChatHandler().Handle(new GetRecordingChatQuery(recording.Id), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Empty(result.Messages);
    }

    [Fact]
    public async Task Chat_NotAReader_ReturnsNotFound()
    {
        UseCaller("Student", false, null);
        var recording = ArrangeRecording(RecordingStatus.Ready);

        var result = await ChatHandler().Handle(new GetRecordingChatQuery(recording.Id), CancellationToken.None);

        Assert.Equal(GetRecordingChatError.NotFound, result.Error);
        messages.VerifyNoOtherCalls();
    }

    /// <summary>Call before arranging a recording: the caller comes with its own course.</summary>
    private void UseCaller(string role, bool owner, EnrollmentStatus? enrollment)
    {
        kit = new ContentTestKit(role, owner);
        if (enrollment is { } status)
        {
            kit.Enrolled(status);
        }
    }

    private SessionRecording ArrangeRecording(RecordingStatus status)
    {
        var id = Guid.NewGuid();
        var prefix = StorageKeys.RecordingPrefix(kit.Course.Id, sessionId, id);
        var recording = SessionRecording.Start(sessionId, id, prefix, "EG_1", Now.AddHours(-2));
        switch (status)
        {
            case RecordingStatus.Processing:
                recording.MarkProcessing();
                break;
            case RecordingStatus.Ready:
                recording.Complete(prefix + "playlist.m3u8", 3600, 100, Now.AddHours(-1));
                break;
            case RecordingStatus.Failed:
                recording.Fail("x", Now.AddHours(-1));
                break;
            case RecordingStatus.Deleted:
                recording.Complete(prefix + "playlist.m3u8", 3600, 100, Now.AddHours(-1));
                recording.Delete(Now);
                break;
        }

        recordings
            .Setup(x => x.GetContextAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RecordingContext(recording, kit.Course.Id, sessionId, "Week 1"));
        return recording;
    }

    private void ArrangeToken(Guid recordingId, DateTimeOffset expiresAt)
    {
        var token = new PlaybackToken(recordingId, kit.UserId, expiresAt);
        signer.Setup(x => x.TryRead("tok", out token)).Returns(true);
    }

    private RecordingReadAccess ReadAccess() => new(recordings.Object, kit.Access);

    private GetRecordingPlaybackQueryHandler PlaybackHandler() =>
        new(ReadAccess(), signer.Object, options, kit.CurrentUser.Object, kit.Time);

    private GetRecordingPlaylistQueryHandler PlaylistHandler() =>
        new(signer.Object, recordings.Object, storage.Object, new PlaylistRewriter(storage.Object), kit.Time);

    private GetRecordingChatQueryHandler ChatHandler() =>
        new(ReadAccess(), recordings.Object, messages.Object);
}
