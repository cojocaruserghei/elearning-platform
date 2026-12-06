using System.Text.Json;
using EducationPlatform.Api.Endpoints.Recordings;
using EducationPlatform.Application.Recordings.Models;
using EducationPlatform.Application.Recordings.UseCases.Queries.GetCourseRecordings;
using EducationPlatform.Application.Recordings.UseCases.Queries.GetRecording;
using EducationPlatform.Application.Recordings.UseCases.Queries.GetRecordingChat;
using EducationPlatform.Application.Recordings.UseCases.Queries.GetRecordingPlayback;
using EducationPlatform.Application.Recordings.UseCases.Queries.GetRecordingPlaylist;
using EducationPlatform.Domain.Enums;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.Recordings;

/// <summary>contracts/recordings-api.md: the five reader endpoints.</summary>
public sealed class RecordingReaderEndpointTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid courseId = Guid.NewGuid();
    private readonly Guid recordingId = Guid.NewGuid();
    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task CourseRecordings_Success_ReturnsTheItemsWithoutInternals()
    {
        sender
            .Setup(x => x.Send(new GetCourseRecordingsQuery(courseId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetCourseRecordingsResult.Success(
                [new RecordingListItem(recordingId, Guid.NewGuid(), "Week 3", RecordingStatus.Ready, Now, Now.AddHours(1), 3600)]));

        var endpoint = Create<GetCourseRecordingsEndpoint>(("CourseId", courseId));
        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        var item = (await ReadJsonAsync(endpoint)).Prop("recordings")[0];
        Assert.Equal("Ready", item.Prop("status").GetString());
        Assert.Equal(3600, item.Prop("durationSeconds").GetInt32());
        var names = item.EnumerateObject().Select(property => property.Name.ToLowerInvariant()).ToList();
        Assert.DoesNotContain("egressid", names);
        Assert.DoesNotContain("failurereason", names);
        Assert.DoesNotContain("storagekeyprefix", names);
    }

    [Fact]
    public async Task CourseRecordings_NotFound_Returns404()
    {
        sender
            .Setup(x => x.Send(It.IsAny<GetCourseRecordingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetCourseRecordingsResult.Failure(GetCourseRecordingsError.NotFound));

        var endpoint = Create<GetCourseRecordingsEndpoint>(("CourseId", courseId));
        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status404NotFound, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal("NotFound", (await ReadJsonAsync(endpoint)).Prop("error").GetString());
    }

    [Fact]
    public async Task Recording_Success_ReturnsTheCourse()
    {
        sender
            .Setup(x => x.Send(new GetRecordingQuery(recordingId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetRecordingResult.Success(
                new RecordingListItem(recordingId, Guid.NewGuid(), "Week 3", RecordingStatus.Processing, Now, null, null),
                courseId,
                "Chemistry"));

        var endpoint = Create<GetRecordingEndpoint>(("RecordingId", recordingId));
        await endpoint.HandleAsync(CancellationToken.None);

        var json = await ReadJsonAsync(endpoint);
        Assert.Equal("Processing", json.Prop("status").GetString());
        Assert.Equal("Chemistry", json.Prop("courseTitle").GetString());
        Assert.Equal(JsonValueKind.Null, json.Prop("endedAt").ValueKind);
    }

    [Fact]
    public async Task Recording_NotFound_Returns404()
    {
        sender
            .Setup(x => x.Send(It.IsAny<GetRecordingQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetRecordingResult.Failure(GetRecordingError.NotFound));

        var endpoint = Create<GetRecordingEndpoint>(("RecordingId", recordingId));
        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status404NotFound, endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task Playback_Success_ReturnsAnAbsoluteEscapedPlaylistUrl()
    {
        sender
            .Setup(x => x.Send(new GetRecordingPlaybackQuery(recordingId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetRecordingPlaybackResult.Success("a+b/c=", Now.AddMinutes(10), Now.AddHours(-1)));

        var endpoint = Create<GetRecordingPlaybackEndpoint>(("RecordingId", recordingId));
        endpoint.HttpContext.Request.Scheme = "https";
        endpoint.HttpContext.Request.Host = new HostString("api.example.com", 8443);
        await endpoint.HandleAsync(CancellationToken.None);

        var json = await ReadJsonAsync(endpoint);
        Assert.Equal(
            $"https://api.example.com:8443/api/recordings/{recordingId:D}/playlist.m3u8?token=a%2Bb%2Fc%3D",
            json.Prop("playlistUrl").GetString());
        Assert.Equal(Now.AddMinutes(10), json.Prop("expiresAt").GetDateTimeOffset());
        Assert.Equal(Now.AddHours(-1), json.Prop("startedAt").GetDateTimeOffset());
    }

    [Theory]
    [InlineData(GetRecordingPlaybackError.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(GetRecordingPlaybackError.RecordingNotReady, StatusCodes.Status409Conflict)]
    public async Task Playback_Error_MapsToStatusAndCode(GetRecordingPlaybackError error, int status)
    {
        sender
            .Setup(x => x.Send(It.IsAny<GetRecordingPlaybackQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetRecordingPlaybackResult.Failure(error));

        var endpoint = Create<GetRecordingPlaybackEndpoint>(("RecordingId", recordingId));
        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal(error.ToString(), (await ReadJsonAsync(endpoint)).Prop("error").GetString());
    }

    [Fact]
    public async Task Playlist_Success_ServesHlsWithoutCaching()
    {
        sender
            .Setup(x => x.Send(new GetRecordingPlaylistQuery(recordingId, "tok"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetRecordingPlaylistResult.Success("#EXTM3U\n"));

        var endpoint = Create<GetRecordingPlaylistEndpoint>(("RecordingId", recordingId));
        endpoint.HttpContext.Request.QueryString = new QueryString("?token=tok");
        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        Assert.StartsWith("application/vnd.apple.mpegurl", endpoint.HttpContext.Response.ContentType);
        Assert.Equal("no-store", endpoint.HttpContext.Response.Headers.CacheControl.ToString());
        Assert.Equal("#EXTM3U\n", await ReadBodyAsync(endpoint));
    }

    [Theory]
    [InlineData(GetRecordingPlaylistError.InvalidToken, StatusCodes.Status401Unauthorized)]
    [InlineData(GetRecordingPlaylistError.NotFound, StatusCodes.Status404NotFound)]
    public async Task Playlist_Error_MapsToStatusWithAnEmptyBody(GetRecordingPlaylistError error, int status)
    {
        sender
            .Setup(x => x.Send(It.IsAny<GetRecordingPlaylistQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetRecordingPlaylistResult.Failure(error));

        var endpoint = Create<GetRecordingPlaylistEndpoint>(("RecordingId", recordingId));
        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal(string.Empty, await ReadBodyAsync(endpoint));
    }

    [Fact]
    public async Task Chat_Success_ReturnsMessagesWithOffsets()
    {
        sender
            .Setup(x => x.Send(new GetRecordingChatQuery(recordingId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetRecordingChatResult.Success(
                Now,
                [new RecordingChatMessage(Guid.NewGuid(), "Ana P.", "Hi", Now.AddSeconds(5), 5000)]));

        var endpoint = Create<GetRecordingChatEndpoint>(("RecordingId", recordingId));
        await endpoint.HandleAsync(CancellationToken.None);

        var message = (await ReadJsonAsync(endpoint)).Prop("messages")[0];
        Assert.Equal(5000, message.Prop("offsetMs").GetInt64());
        Assert.Equal("Ana P.", message.Prop("senderDisplayName").GetString());
    }

    [Fact]
    public async Task Chat_NotFound_Returns404()
    {
        sender
            .Setup(x => x.Send(It.IsAny<GetRecordingChatQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetRecordingChatResult.Failure(GetRecordingChatError.NotFound));

        var endpoint = Create<GetRecordingChatEndpoint>(("RecordingId", recordingId));
        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status404NotFound, endpoint.HttpContext.Response.StatusCode);
    }

    private TEndpoint Create<TEndpoint>(params (string Name, Guid Value)[] route)
        where TEndpoint : class, IEndpoint
    {
        var endpoint = Factory.Create<TEndpoint>(sender.Object);
        foreach (var (name, value) in route)
        {
            endpoint.HttpContext.Request.RouteValues[name] = value;
        }

        endpoint.HttpContext.Request.Scheme = "http";
        endpoint.HttpContext.Request.Host = new HostString("localhost", 5253);
        endpoint.HttpContext.Response.Body = new MemoryStream();
        return endpoint;
    }

    private static async Task<JsonElement> ReadJsonAsync(IEndpoint endpoint)
    {
        endpoint.HttpContext.Response.Body.Position = 0;
        using var document = await JsonDocument.ParseAsync(endpoint.HttpContext.Response.Body);
        return document.RootElement.Clone();
    }

    private static async Task<string> ReadBodyAsync(IEndpoint endpoint)
    {
        endpoint.HttpContext.Response.Body.Position = 0;
        return await new StreamReader(endpoint.HttpContext.Response.Body).ReadToEndAsync();
    }
}

/// <summary>The test factory serializes with the default (PascalCase) options; the app uses camelCase.</summary>
internal static class JsonElementExtensions
{
    public static JsonElement Prop(this JsonElement element, string name)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return property.Value;
            }
        }

        throw new KeyNotFoundException(name);
    }
}
