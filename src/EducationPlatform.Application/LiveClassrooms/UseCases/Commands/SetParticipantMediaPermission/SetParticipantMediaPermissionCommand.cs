using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.SetParticipantMediaPermission;

public sealed record SetParticipantMediaPermissionCommand(
    Guid ClassroomId,
    Guid ParticipantId,
    bool CanPublishMedia)
    : IRequest<SetParticipantMediaPermissionResult>;
