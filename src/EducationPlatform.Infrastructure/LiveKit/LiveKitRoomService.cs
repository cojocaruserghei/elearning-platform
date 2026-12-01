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
            Room = $"classroom-{classroomId:N}",
            Identity = participantId.ToString("N")
        };

        await _roomServiceClient.RemoveParticipant(request);
    }
}
