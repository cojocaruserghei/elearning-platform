using EducationPlatform.Application.LiveClassrooms.DTO;

namespace EducationPlatform.Application.LiveClassrooms.Interfaces;

public interface IClassroomConnectionTokenProvider
{
    Task<ClassroomConnectionToken> GenerateAsync(
        Guid classroomId,
        Guid participantId,
        string participantName,
        bool isModerator,
        CancellationToken cancellationToken = default);
}
