using EducationPlatform.Application.LiveClassrooms.Access;
using EducationPlatform.Application.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetClassroomMessages;

/// <summary>The latest messages of an open classroom, sent to a hub connection when it connects.</summary>
public sealed class GetClassroomMessagesQueryHandler(
    IClassroomAccessService accessService,
    IClassroomMessageRepository messageRepository)
    : IRequestHandler<GetClassroomMessagesQuery, GetClassroomMessagesResult>
{
    public async Task<GetClassroomMessagesResult> Handle(
        GetClassroomMessagesQuery request,
        CancellationToken cancellationToken)
    {
        var accessResult = await accessService.CheckAsync(request.ClassroomId, cancellationToken);

        if (!accessResult.Succeeded)
        {
            return GetClassroomMessagesResult.Failure(
                accessResult.Error == ClassroomAccessError.NotFound
                    ? GetClassroomMessagesError.NotFound
                    : GetClassroomMessagesError.Forbidden);
        }

        var classroom = accessResult.Access!.Classroom;

        if (classroom.Status != LiveClassroomStatus.Open)
        {
            return GetClassroomMessagesResult.Failure(GetClassroomMessagesError.ClassroomClosed);
        }

        var messages = await messageRepository.GetRecentAsync(
            classroom.Id,
            request.Limit,
            cancellationToken);

        return GetClassroomMessagesResult.Success(
            await ClassroomChatMessage.FromAsync(messages, messageRepository, cancellationToken));
    }
}
