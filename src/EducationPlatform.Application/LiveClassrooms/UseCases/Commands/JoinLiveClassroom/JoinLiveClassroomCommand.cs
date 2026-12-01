using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.JoinLiveClassroom;

public sealed record JoinLiveClassroomCommand(Guid ClassroomId)
    : IRequest<JoinLiveClassroomResult>;
