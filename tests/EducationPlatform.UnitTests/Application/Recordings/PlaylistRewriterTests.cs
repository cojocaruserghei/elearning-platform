using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Recordings.Services;
using Moq;

namespace EducationPlatform.UnitTests.Application.Recordings;

/// <summary>Research R7: segment lines become signed URLs; tags stay.</summary>
public sealed class PlaylistRewriterTests
{
    private const string Prefix = "recordings/c/s/r/";

    private const string Playlist = """
        #EXTM3U
        #EXT-X-VERSION:3
        #EXT-X-TARGETDURATION:6
        #EXT-X-MEDIA-SEQUENCE:0
        #EXT-X-PROGRAM-DATE-TIME:2026-12-06T09:00:04.120Z
        #EXTINF:6.000,
        playlist_00000.ts
        #EXT-X-PROGRAM-DATE-TIME:2026-12-06T09:00:10.120Z
        #EXTINF:6.000,
        playlist_00001.ts
        #EXT-X-ENDLIST
        """;

    private readonly Mock<IFileStorage> storage = new();
    private readonly List<(string Key, string ContentType, TimeSpan Lifetime)> signed = [];

    public PlaylistRewriterTests() =>
        storage
            .Setup(x => x.GetStreamUrl(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>()))
            .Returns<string, string, TimeSpan>((key, contentType, lifetime) =>
            {
                signed.Add((key, contentType, lifetime));
                return new SignedUrl(new Uri($"http://storage.test/{key}?sig=a%20b"), DateTimeOffset.UnixEpoch);
            });

    [Fact]
    public void Rewrite_ReplacesEverySegmentAndKeepsTheTagsInOrder()
    {
        var result = Rewrite(Playlist);

        Assert.NotNull(result);
        var lines = result.Content.TrimEnd('\n').Split('\n');
        Assert.Equal(
            [
                "#EXTM3U",
                "#EXT-X-VERSION:3",
                "#EXT-X-TARGETDURATION:6",
                "#EXT-X-MEDIA-SEQUENCE:0",
                "#EXT-X-PROGRAM-DATE-TIME:2026-12-06T09:00:04.120Z",
                "#EXTINF:6.000,",
                $"http://storage.test/{Prefix}playlist_00000.ts?sig=a%20b",
                "#EXT-X-PROGRAM-DATE-TIME:2026-12-06T09:00:10.120Z",
                "#EXTINF:6.000,",
                $"http://storage.test/{Prefix}playlist_00001.ts?sig=a%20b",
                "#EXT-X-ENDLIST"
            ],
            lines);
        Assert.Equal(
            [
                (Prefix + "playlist_00000.ts", "video/mp2t", TimeSpan.FromMinutes(7)),
                (Prefix + "playlist_00001.ts", "video/mp2t", TimeSpan.FromMinutes(7))
            ],
            signed);
    }

    [Fact]
    public void Rewrite_ReturnsTheFirstSegmentsProgramDateTime()
    {
        var result = Rewrite(Playlist);

        Assert.Equal(new DateTimeOffset(2026, 12, 6, 9, 0, 4, 120, TimeSpan.Zero), result!.FirstProgramDateTime);
    }

    [Fact]
    public void Rewrite_WithoutProgramDateTime_ReturnsNull()
    {
        Assert.Null(Rewrite("#EXTM3U\n#EXTINF:6.000,\nseg.ts\n")!.FirstProgramDateTime);
    }

    [Theory]
    [InlineData("https://evil.test/seg.ts")]
    [InlineData("/recordings/x/seg.ts")]
    [InlineData("../other/seg.ts")]
    [InlineData("sub/seg.ts")]
    [InlineData("seg.ts?x=1")]
    [InlineData("..\\seg.ts")]
    public void Rewrite_SegmentThatIsNotAPlainFileName_RefusesThePlaylist(string segment)
    {
        Assert.Null(Rewrite($"#EXTM3U\n#EXTINF:6.000,\n{segment}\n"));
        Assert.Empty(signed);
    }

    [Fact]
    public void Rewrite_CrLfLines_AreRead()
    {
        var result = Rewrite("#EXTM3U\r\n#EXTINF:6.000,\r\nseg.ts\r\n");

        Assert.Equal($"#EXTM3U\n#EXTINF:6.000,\nhttp://storage.test/{Prefix}seg.ts?sig=a%20b\n", result!.Content);
    }

    private PlaylistRewrite? Rewrite(string playlist) =>
        new PlaylistRewriter(storage.Object).Rewrite(new StringReader(playlist), Prefix, TimeSpan.FromMinutes(7));
}
