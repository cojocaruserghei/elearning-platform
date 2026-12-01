using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetClassroomMessages;

public sealed record GetClassroomMessagesQuery(
    Guid ClassroomId,
    int Limit = 50)
    : IRequest<GetClassroomMessagesResult>;
