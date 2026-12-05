using EducationPlatform.Application.LiveClassrooms.DTO;

namespace EducationPlatform.Application.LiveClassrooms.Interfaces;

public interface IClassroomConnectionTokenProvider
{
    /// <param name="canPublishMedia">
    /// Allows audio, video and screen share. True for moderators, and for students a moderator allowed
    /// (004 FR-011b).
    /// </param>
    Task<ClassroomConnectionToken> GenerateAsync(
        Guid classroomId,
        Guid participantId,
        string participantName,
        bool isModerator,
        bool canPublishMedia,
        CancellationToken cancellationToken = default);
}
