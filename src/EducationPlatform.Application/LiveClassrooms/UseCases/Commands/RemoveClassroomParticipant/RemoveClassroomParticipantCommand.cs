using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.RemoveClassroomParticipant;

public sealed record RemoveClassroomParticipantCommand(
    Guid ClassroomId,
    Guid ParticipantId)
    : IRequest<RemoveClassroomParticipantResult>;
