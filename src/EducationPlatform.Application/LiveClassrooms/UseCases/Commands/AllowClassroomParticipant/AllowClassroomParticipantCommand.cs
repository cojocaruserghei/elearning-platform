using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.AllowClassroomParticipant;

public sealed record AllowClassroomParticipantCommand(
    Guid ClassroomId,
    Guid ParticipantId)
    : IRequest<AllowClassroomParticipantResult>;
