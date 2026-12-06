using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Access;
using EducationPlatform.Application.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.ShareClassroomMaterial;

/// <summary>
/// 017 FR-012, FR-012a and contracts/classroom-hub.md: only the course's teacher shares, while the classroom
/// is Open, a material of the same course that is Clean, or Pending and uploaded by them in the last
/// 10 minutes (a file just uploaded from the classroom, still being scanned). Students see "Checking…"
/// until the scan finishes, and a Pending file can't be downloaded until then.
/// </summary>
public sealed class ShareClassroomMaterialCommandHandler(
    IClassroomAccessService accessService,
    ICourseMaterialRepository materialRepository,
    IUserProfileRepository userProfileRepository,
    IClassroomMessageRepository messageRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<ShareClassroomMaterialCommand, ShareClassroomMaterialResult>
{
    /// <summary>How long after its upload a Pending material can still be shared.</summary>
    public static readonly TimeSpan PendingShareWindow = TimeSpan.FromMinutes(10);

    public async Task<ShareClassroomMaterialResult> Handle(
        ShareClassroomMaterialCommand request,
        CancellationToken cancellationToken)
    {
        var accessResult = await accessService.CheckAsync(request.ClassroomId, cancellationToken);

        if (!accessResult.Succeeded)
        {
            return ShareClassroomMaterialResult.Failure(
                accessResult.Error == ClassroomAccessError.NotFound
                    ? ShareClassroomMaterialError.NotFound
                    : ShareClassroomMaterialError.Forbidden);
        }

        var access = accessResult.Access!;

        // FR-014: the course's teacher only; an Admin moderates but doesn't share.
        if (access.Course.TeacherId != access.UserId)
        {
            return ShareClassroomMaterialResult.Failure(ShareClassroomMaterialError.Forbidden);
        }

        if (access.Classroom.Status != LiveClassroomStatus.Open)
        {
            return ShareClassroomMaterialResult.Failure(ShareClassroomMaterialError.ClassroomClosed);
        }

        var content = request.Content?.Trim();

        if (content?.Length > ClassroomMessage.MaxContentLength)
        {
            return ShareClassroomMaterialResult.Failure(ShareClassroomMaterialError.MessageTooLong);
        }

        var material = await materialRepository.GetByIdAsync(request.MaterialId, cancellationToken);

        if (material is null)
        {
            return ShareClassroomMaterialResult.Failure(ShareClassroomMaterialError.MaterialNotFound);
        }

        if (material.CourseId != access.Course.Id)
        {
            return ShareClassroomMaterialResult.Failure(ShareClassroomMaterialError.MaterialInOtherCourse);
        }

        var now = timeProvider.GetUtcNow();

        switch (material.ScanStatus)
        {
            case ScanStatus.Infected:
                return ShareClassroomMaterialResult.Failure(ShareClassroomMaterialError.MaterialRejected);

            case ScanStatus.Pending when material.UploadedById != access.UserId
                                         || now - material.UploadedAt > PendingShareWindow:
                return ShareClassroomMaterialResult.Failure(ShareClassroomMaterialError.MaterialNotReady);
        }

        var displayName = ParticipantNames.Resolve(
            access.UserId,
            await userProfileRepository.GetDisplayNameAsync(access.UserId, cancellationToken));

        var message = ClassroomMessage.Create(
            access.Classroom.Id,
            access.UserId,
            displayName,
            content,
            now,
            material.Id);

        await messageRepository.AddAsync(message, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var card = new SharedMaterialCard(
            material.Id,
            material.FileName,
            material.ContentType,
            material.SizeBytes,
            material.ScanStatus.ToString());

        return ShareClassroomMaterialResult.Success(
            ClassroomChatMessage.From(message, new Dictionary<Guid, SharedMaterialCard> { [material.Id] = card }));
    }
}
