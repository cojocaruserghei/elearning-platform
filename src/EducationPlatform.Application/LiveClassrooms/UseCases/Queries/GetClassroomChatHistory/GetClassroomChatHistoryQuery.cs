using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetClassroomChatHistory;

public sealed record GetClassroomChatHistoryQuery(
    Guid ClassroomId,
    int PageNumber = 1,
    int PageSize = 50)
    : IRequest<GetClassroomChatHistoryResult>;
