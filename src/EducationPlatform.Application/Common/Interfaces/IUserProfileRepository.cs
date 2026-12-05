namespace EducationPlatform.Application.Common.Interfaces;

public interface IUserProfileRepository
{
    Task<string?> GetDisplayNameAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>The display names of the users that exist among <paramref name="userIds"/>, in one query.</summary>
    Task<IReadOnlyDictionary<Guid, string>> GetDisplayNamesAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default);
}
