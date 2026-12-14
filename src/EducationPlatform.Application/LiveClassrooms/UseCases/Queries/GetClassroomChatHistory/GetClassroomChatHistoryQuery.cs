using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetClassroomChatHistory;

/// <summary>
/// With a <paramref name="MessageId"/> of this classroom the answer is the page that contains it, whatever
/// <paramref name="PageNumber"/> is; another ID is ignored (029 contracts/questions-api.md section 9).
/// </summary>
public sealed record GetClassroomChatHistoryQuery(
    Guid ClassroomId,
    int PageNumber = 1,
    int PageSize = 50,
    Guid? MessageId = null)
    : IRequest<GetClassroomChatHistoryResult>;
