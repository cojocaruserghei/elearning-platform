using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Recordings.Interfaces;
using EducationPlatform.Application.Recordings.Jobs.DeleteRecordingFiles;
using EducationPlatform.Application.Recordings.Services;
using EducationPlatform.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Application.Recordings.UseCases.Commands.DeleteRecording;

/// <summary>
/// An Admin deletes a Ready or Failed recording (spec 013 US3, research R12): the row becomes Deleted and
/// stays for audit, and its files are deleted in the background, in the same unit of work. The endpoint's
/// <c>AdminOnly</c> policy is the access check; the deletion is logged with the admin's ID.
/// </summary>
public sealed class DeleteRecordingCommandHandler(
    ISessionRecordingRepository recordings,
    IJobScheduler jobScheduler,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ILogger<DeleteRecordingCommandHandler> logger)
    : IRequestHandler<DeleteRecordingCommand, DeleteRecordingResult>
{
    public async Task<DeleteRecordingResult> Handle(DeleteRecordingCommand request, CancellationToken cancellationToken)
    {
        var recording = await recordings.GetByIdAsync(request.RecordingId, cancellationToken);
        if (recording is null || recording.Status == RecordingStatus.Deleted)
        {
            return DeleteRecordingResult.Failure(DeleteRecordingError.NotFound);
        }

        if (recording.Status is RecordingStatus.Recording or RecordingStatus.Processing)
        {
            return DeleteRecordingResult.Failure(DeleteRecordingError.RecordingInProgress);
        }

        recording.Delete(timeProvider.GetUtcNow());
        jobScheduler.Enqueue(new DeleteRecordingFilesJob(recording.StorageKeyPrefix));

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return DeleteRecordingResult.Failure(DeleteRecordingError.ConcurrentChange);
        }

        var session = await recordings.GetSessionInfoAsync(recording.CourseSessionId, cancellationToken);
        RecordingLog.RecordingDeleted(
            logger,
            recording.Id,
            recording.CourseSessionId,
            session?.CourseId ?? Guid.Empty,
            currentUser.UserId ?? Guid.Empty);

        return DeleteRecordingResult.Success();
    }
}
