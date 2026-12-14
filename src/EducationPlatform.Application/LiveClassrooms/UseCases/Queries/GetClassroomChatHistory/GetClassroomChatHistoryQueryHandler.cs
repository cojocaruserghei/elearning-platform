using EducationPlatform.Application.LiveClassrooms.Access;
using EducationPlatform.Application.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetClassroomChatHistory;

/// <summary>
/// 004 FR-015: the course's teacher, admins and actively enrolled students read a classroom's chat,
/// oldest first, in any classroom status. It's read-only: posting stays on the hub, and only while Open.
/// A participant removed from an open classroom can't read it until a moderator lifts the block.
/// </summary>
public sealed class GetClassroomChatHistoryQueryHandler(
    IClassroomAccessService accessService,
    IClassroomBlockStore blockStore,
    IClassroomMessageRepository messageRepository)
    : IRequestHandler<GetClassroomChatHistoryQuery, GetClassroomChatHistoryResult>
{
    public async Task<GetClassroomChatHistoryResult> Handle(
        GetClassroomChatHistoryQuery request,
        CancellationToken cancellationToken)
    {
        var accessResult = await accessService.CheckAsync(request.ClassroomId, cancellationToken);

        if (!accessResult.Succeeded)
        {
            return GetClassroomChatHistoryResult.Failure(
                accessResult.Error == ClassroomAccessError.NotFound
                    ? GetClassroomChatHistoryError.NotFound
                    : GetClassroomChatHistoryError.Forbidden);
        }

        var access = accessResult.Access!;

        if (!access.IsModerator &&
            await blockStore.IsBlockedAsync(access.Classroom.Id, access.UserId, cancellationToken))
        {
            return GetClassroomChatHistoryResult.Failure(GetClassroomChatHistoryError.Forbidden);
        }

        var pageNumber = request.PageNumber;
        if (request.MessageId is { } messageId &&
            await messageRepository.GetPositionAsync(access.Classroom.Id, messageId, cancellationToken) is { } position)
        {
            pageNumber = (position / request.PageSize) + 1;
        }

        var (messages, totalCount) = await messageRepository.GetPageAsync(
            access.Classroom.Id,
            pageNumber,
            request.PageSize,
            cancellationToken);

        return GetClassroomChatHistoryResult.Success(
            await ClassroomChatMessage.FromAsync(messages, messageRepository, cancellationToken),
            totalCount,
            pageNumber,
            request.PageSize);
    }
}
