using System.Text;
using System.Text.Json;
using EducationPlatform.Infrastructure.LiveKit;
using Livekit.Server.Sdk.Dotnet;
using Microsoft.Extensions.Options;
using Moq;

namespace EducationPlatform.UnitTests.Infrastructure.LiveKit;

public sealed class LiveKitClassroomConnectionTokenProviderTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid classroomId = Guid.NewGuid();
    private readonly Guid participantId = Guid.NewGuid();

    [Fact]
    public async Task GenerateAsync_Student_JoinsAndSubscribesButCannotPublish()
    {
        var video = await GenerateVideoGrantAsync(isModerator: false, canPublishMedia: false);

        Assert.True(video.GetProperty("roomJoin").GetBoolean());
        Assert.Equal($"classroom-{classroomId:N}", video.GetProperty("room").GetString());
        Assert.True(video.GetProperty("canSubscribe").GetBoolean());
        Assert.False(video.GetProperty("canPublish").GetBoolean());
        Assert.False(video.GetProperty("canPublishData").GetBoolean());
        Assert.False(TryGetBoolean(video, "roomAdmin"));
        Assert.False(video.TryGetProperty("canPublishSources", out _));
    }

    [Fact]
    public async Task GenerateAsync_Moderator_IsRoomAdminAndPublishesEverySource()
    {
        // 004 FR-011c: moderators can always share their screen.
        var video = await GenerateVideoGrantAsync(isModerator: true, canPublishMedia: true);

        Assert.True(video.GetProperty("roomAdmin").GetBoolean());
        Assert.True(video.GetProperty("canPublish").GetBoolean());
        Assert.False(video.GetProperty("canPublishData").GetBoolean());
        Assert.Equal(
            ["camera", "microphone", "screen_share", "screen_share_audio"],
            video.GetProperty("canPublishSources").EnumerateArray().Select(source => source.GetString()));
    }

    [Theory]
    [InlineData("https://192.168.0.10:7443", "wss://192.168.0.10:7443")]
    [InlineData("wss://classes.example.test", "wss://classes.example.test")]
    public async Task GenerateAsync_PublicUrlSet_ReturnsIt(string publicUrl, string expected)
    {
        var token = await CreateProvider(publicUrl).GenerateAsync(
            Guid.NewGuid(), Guid.NewGuid(), "Sam", isModerator: false, canPublishMedia: false);

        Assert.Equal(expected, token.ServerUrl);
    }

    [Fact]
    public async Task GenerateAsync_SetsIdentityNameAndExpiry()
    {
        var (token, claims) = await GenerateAsync(isModerator: false, canPublishMedia: false, name: "  Sam  ");

        Assert.Equal(participantId.ToString("N"), claims.GetProperty("sub").GetString());
        Assert.Equal("Sam", claims.GetProperty("name").GetString());
        Assert.Equal("ws://localhost:7880", token.ServerUrl);
        Assert.Equal(Now.AddMinutes(30), token.ExpiresAt);
    }

    [Fact]
    public void CreateObserverGrants_IsHiddenSubscribeOnlyAndNeverModerates()
    {
        // 016 data-model.md "Observer token".
        var grants = LiveKitMediaPermissions.CreateObserverGrants(classroomId);

        Assert.True(grants.RoomJoin);
        Assert.Equal($"classroom-{classroomId:N}", grants.Room);
        Assert.True(grants.Hidden);
        Assert.True(grants.CanSubscribe);
        Assert.False(grants.CanPublish);
        Assert.False(grants.CanPublishData);
        Assert.Empty(grants.CanPublishSources);
        Assert.False(grants.RoomAdmin);
    }

    [Fact]
    public async Task GenerateObserverAsync_UsesTheObserverIdentityAndGrants()
    {
        var token = await CreateProvider().GenerateObserverAsync(classroomId, participantId, "  Ada Admin  ");
        var claims = ReadClaims(token.AccessToken);
        var video = claims.GetProperty("video");

        Assert.Equal($"observer-{participantId:N}", claims.GetProperty("sub").GetString());
        Assert.Equal("Ada Admin", claims.GetProperty("name").GetString());
        Assert.True(video.GetProperty("hidden").GetBoolean());
        Assert.True(video.GetProperty("canSubscribe").GetBoolean());
        Assert.False(video.GetProperty("canPublish").GetBoolean());
        Assert.False(video.GetProperty("canPublishData").GetBoolean());
        Assert.False(TryGetBoolean(video, "roomAdmin"));
        Assert.Equal($"classroom-{classroomId:N}", video.GetProperty("room").GetString());
        Assert.Equal(Now.AddMinutes(30), token.ExpiresAt);
    }

    [Fact]
    public void CreatePermission_Revoked_CannotPublishAnySource()
    {
        var permission = LiveKitMediaPermissions.CreatePermission(canPublishMedia: false);

        Assert.False(permission.CanPublish);
        Assert.True(permission.CanSubscribe);
        Assert.False(permission.CanPublishData);
        Assert.Empty(permission.CanPublishSources);
    }

    [Fact]
    public void CreatePermission_Granted_CoversCameraMicrophoneAndScreenShare()
    {
        // 004 FR-011b and FR-011c.
        var permission = LiveKitMediaPermissions.CreatePermission(canPublishMedia: true);

        Assert.True(permission.CanPublish);
        Assert.True(permission.CanSubscribe);
        Assert.False(permission.CanPublishData);
        Assert.Equal(
            [TrackSource.Camera, TrackSource.Microphone, TrackSource.ScreenShare, TrackSource.ScreenShareAudio],
            permission.CanPublishSources);
    }

    [Theory]
    [InlineData(true, "moderator")]
    [InlineData(false, "participant")]
    public async Task GenerateAsync_CarriesTheRoleAttributeForTheRecordingLayout(bool isModerator, string role)
    {
        // 013 research R6.
        var (_, claims) = await GenerateAsync(isModerator, canPublishMedia: isModerator, name: "Sam");

        Assert.Equal(role, claims.GetProperty("attributes").GetProperty("role").GetString());
    }

    private async Task<JsonElement> GenerateVideoGrantAsync(bool isModerator, bool canPublishMedia) =>
        (await GenerateAsync(isModerator, canPublishMedia, "Sam")).Claims.GetProperty("video");

    private async Task<(EducationPlatform.Application.LiveClassrooms.DTO.ClassroomConnectionToken Token, JsonElement Claims)> GenerateAsync(
        bool isModerator,
        bool canPublishMedia,
        string name)
    {
        var token = await CreateProvider().GenerateAsync(classroomId, participantId, name, isModerator, canPublishMedia);

        return (token, ReadClaims(token.AccessToken));
    }

    private static LiveKitClassroomConnectionTokenProvider CreateProvider(string? publicUrl = null)
    {
        var timeProvider = new Mock<TimeProvider>();
        timeProvider.Setup(provider => provider.GetUtcNow()).Returns(Now);

        return new LiveKitClassroomConnectionTokenProvider(
            Options.Create(new LiveKitOptions
            {
                Url = "http://localhost:7880",
                PublicUrl = publicUrl,
                ApiKey = "test-key",
                ApiSecret = "test-secret-that-is-long-enough-for-hmac-sha256",
                TokenLifetimeMinutes = 30
            }),
            timeProvider.Object);
    }

    private static JsonElement ReadClaims(string accessToken)
    {
        var payload = accessToken.Split('.')[1].Replace('-', '+').Replace('_', '/');
        payload = payload.PadRight(payload.Length + ((4 - payload.Length % 4) % 4), '=');
        return JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(payload))).RootElement.Clone();
    }

    private static bool TryGetBoolean(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.GetBoolean();
}
