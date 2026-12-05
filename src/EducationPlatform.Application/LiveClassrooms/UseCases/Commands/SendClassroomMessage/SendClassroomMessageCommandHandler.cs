using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Access;
using EducationPlatform.Application.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.SendClassroomMessage;

public sealed class SendClassroomMessageCommandHandler(
    IClassroomAccessService accessService,
    IClassroomBlockStore blockStore,
    IUserProfileRepository userProfileRepository,
    IClassroomMessageRepository messageRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<SendClassroomMessageCommand, SendClassroomMessageResult>
{
    public async Task<SendClassroomMessageResult> Handle(
        SendClassroomMessageCommand request,
        CancellationToken cancellationToken)
    {
        var accessResult = await accessService.CheckAsync(request.ClassroomId, cancellationToken);

        if (!accessResult.Succeeded)
        {
            return SendClassroomMessageResult.Failure(
                accessResult.Error == ClassroomAccessError.NotFound
                    ? SendClassroomMessageError.NotFound
                    : SendClassroomMessageError.Forbidden);
        }

        var access = accessResult.Access!;

        if (access.Classroom.Status != LiveClassroomStatus.Open)
        {
            return SendClassroomMessageResult.Failure(SendClassroomMessageError.ClassroomClosed);
        }

        // 004 FR-011a: a removed participant can't post, even from a connection that wasn't closed yet.
        if (!access.IsModerator &&
            await blockStore.IsBlockedAsync(access.Classroom.Id, access.UserId, cancellationToken))
        {
            return SendClassroomMessageResult.Failure(SendClassroomMessageError.Forbidden);
        }

        var displayName = ParticipantNames.Resolve(
            access.UserId,
            await userProfileRepository.GetDisplayNameAsync(access.UserId, cancellationToken));

        var message = ClassroomMessage.Create(
            access.Classroom.Id,
            access.UserId,
            displayName,
            request.Content,
            timeProvider.GetUtcNow());

        await messageRepository.AddAsync(message, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return SendClassroomMessageResult.Success(ClassroomChatMessage.From(message));
    }
}
