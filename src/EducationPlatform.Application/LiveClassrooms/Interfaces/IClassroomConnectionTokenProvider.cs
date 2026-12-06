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

    /// <summary>
    /// A hidden, subscribe-only pass for an Admin watching the classroom (016 US3). The identity is
    /// <c>observer-&lt;userId:N&gt;</c>, so it never collides with the user's own participant identity.
    /// </summary>
    Task<ClassroomConnectionToken> GenerateObserverAsync(
        Guid classroomId,
        Guid userId,
        string displayName,
        CancellationToken cancellationToken = default);
}
