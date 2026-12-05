using EducationPlatform.Application.LiveClassrooms.Interfaces;
using Livekit.Server.Sdk.Dotnet;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.LiveKit;

public sealed class LiveKitRoomService(
    IOptions<LiveKitOptions> options)
    : ILiveKitRoomService
{
    private readonly RoomServiceClient _roomServiceClient = new(
        options.Value.Url,
        options.Value.ApiKey,
        options.Value.ApiSecret);

    public async Task RemoveParticipantAsync(
        Guid classroomId,
        Guid participantId,
        CancellationToken cancellationToken = default)
    {
        if (classroomId == Guid.Empty)
        {
            throw new ArgumentException(
                "Classroom ID cannot be empty.",
                nameof(classroomId));
        }

        if (participantId == Guid.Empty)
        {
            throw new ArgumentException(
                "Participant ID cannot be empty.",
                nameof(participantId));
        }

        cancellationToken.ThrowIfCancellationRequested();

        var request = new RoomParticipantIdentity
        {
            Room = GetRoomName(classroomId),
            Identity = participantId.ToString("N")
        };

        try
        {
            await _roomServiceClient.RemoveParticipant(request);
        }
        catch (TwirpException exception) when (exception.Status == 404)
        {
            // Not in the LiveKit room (only on the hub): the block still keeps them out.
        }
    }

    public async Task<bool> UpdateMediaPermissionAsync(
        Guid classroomId,
        Guid participantId,
        bool canPublishMedia,
        CancellationToken cancellationToken = default)
    {
        if (classroomId == Guid.Empty)
        {
            throw new ArgumentException(
                "Classroom ID cannot be empty.",
                nameof(classroomId));
        }

        if (participantId == Guid.Empty)
        {
            throw new ArgumentException(
                "Participant ID cannot be empty.",
                nameof(participantId));
        }

        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            await _roomServiceClient.UpdateParticipant(new UpdateParticipantRequest
            {
                Room = GetRoomName(classroomId),
                Identity = participantId.ToString("N"),
                Permission = LiveKitMediaPermissions.CreatePermission(canPublishMedia)
            });

            return true;
        }
        catch (TwirpException exception) when (exception.Status == 404)
        {
            return false;
        }
    }

    public async Task DeleteRoomAsync(
        Guid classroomId,
        CancellationToken cancellationToken = default)
    {
        if (classroomId == Guid.Empty)
        {
            throw new ArgumentException(
                "Classroom ID cannot be empty.",
                nameof(classroomId));
        }

        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            await _roomServiceClient.DeleteRoom(new DeleteRoomRequest
            {
                Room = GetRoomName(classroomId)
            });
        }
        catch (TwirpException exception) when (exception.Status == 404)
        {
            // Already gone (closed by LiveKit's empty timeout or an earlier run): nothing to do.
        }
    }

    private static string GetRoomName(Guid classroomId) =>
        LiveKitRoomNames.For(classroomId);
}
