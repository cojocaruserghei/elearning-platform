using EducationPlatform.Application.Common.Models;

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

    /// <summary>The user's display name and active flag, or null when the user doesn't exist (027).</summary>
    Task<UserSummary?> GetSummaryAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
