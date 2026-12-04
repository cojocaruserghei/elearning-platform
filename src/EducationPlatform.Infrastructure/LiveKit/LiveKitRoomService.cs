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

        await _roomServiceClient.RemoveParticipant(request);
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
        $"classroom-{classroomId:N}";
}
