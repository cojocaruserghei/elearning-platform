using Livekit.Server.Sdk.Dotnet;

namespace EducationPlatform.Infrastructure.LiveKit;

/// <summary>
/// What a classroom participant may publish (004 FR-011b and FR-011c): camera, microphone and screen
/// share with its audio, or nothing. Nobody publishes data.
/// </summary>
public static class LiveKitMediaPermissions
{
    public static readonly IReadOnlyList<TrackSource> MediaSources =
    [
        TrackSource.Camera,
        TrackSource.Microphone,
        TrackSource.ScreenShare,
        TrackSource.ScreenShareAudio
    ];

    /// <summary>The token grant names of <see cref="MediaSources"/>.</summary>
    public static readonly IReadOnlyList<string> MediaSourceNames =
    [
        "camera",
        "microphone",
        "screen_share",
        "screen_share_audio"
    ];

    public static VideoGrants CreateGrants(Guid classroomId, bool isModerator, bool canPublishMedia)
    {
        var grants = new VideoGrants
        {
            RoomJoin = true,
            Room = LiveKitRoomNames.For(classroomId),
            CanPublish = canPublishMedia,
            CanSubscribe = true,
            CanPublishData = false,
            RoomAdmin = isModerator
        };

        if (canPublishMedia)
        {
            grants.CanPublishSources = [.. MediaSourceNames];
        }

        return grants;
    }

    /// <summary>
    /// The grants of an Admin watching a classroom (016 data-model.md "Observer token"): hidden from
    /// everyone, subscribe only, never publishes media or data and never moderates.
    /// </summary>
    public static VideoGrants CreateObserverGrants(Guid classroomId) =>
        new()
        {
            RoomJoin = true,
            Room = LiveKitRoomNames.For(classroomId),
            CanPublish = false,
            CanSubscribe = true,
            CanPublishData = false,
            CanPublishSources = [],
            RoomAdmin = false,
            Hidden = true
        };

    public static ParticipantPermission CreatePermission(bool canPublishMedia)
    {
        var permission = new ParticipantPermission
        {
            CanPublish = canPublishMedia,
            CanSubscribe = true,
            CanPublishData = false
        };

        if (canPublishMedia)
        {
            permission.CanPublishSources.Add(MediaSources);
        }

        return permission;
    }
}

public static class LiveKitRoomNames
{
    public static string For(Guid classroomId) => $"classroom-{classroomId:N}";
}
