namespace EducationPlatform.Application.Common.Interfaces;

public interface IUserProfileRepository
{
    Task<string?> GetDisplayNameAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
