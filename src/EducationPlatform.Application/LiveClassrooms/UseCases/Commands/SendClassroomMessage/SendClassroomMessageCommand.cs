using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.SendClassroomMessage;

public sealed record SendClassroomMessageCommand(
    Guid ClassroomId,
    string Content)
    : IRequest<SendClassroomMessageResult>;
