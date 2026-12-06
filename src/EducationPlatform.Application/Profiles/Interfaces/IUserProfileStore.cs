using EducationPlatform.Application.Profiles.Models;

namespace EducationPlatform.Application.Profiles.Interfaces;

/// <summary>
/// The profile columns of a user account (research R1). The write methods change tracked rows only and
/// set a new concurrency stamp; the caller saves through <c>IUnitOfWork</c>, which reports a lost race as
/// <c>ConcurrencyConflictException</c>. Every write keeps the invariants of data-model.md "ApplicationUser".
/// </summary>
public interface IUserProfileStore
{
    Task<UserProfile?> GetAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>The teacher view; reads only its four columns, whatever the user's status (research R6).</summary>
    Task<LimitedUserProfile?> GetLimitedAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Sets the display name, bio and language. False when the user doesn't exist.</summary>
    Task<bool> UpdateDetailsAsync(
        Guid userId,
        string displayName,
        string? bio,
        string? preferredLanguage,
        CancellationToken cancellationToken = default);

    Task<AvatarState?> GetAvatarStateAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Makes <paramref name="pendingKey"/> the pending upload (status Pending). Returns the state before
    /// the change, or null when the user doesn't exist.
    /// </summary>
    Task<AvatarState?> StartAvatarUploadAsync(
        Guid userId,
        string pendingKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Makes <paramref name="avatarKey"/> the avatar (status Clean), only while <paramref name="pendingKey"/>
    /// is still the pending upload. Returns the state before the change, or null when the user is gone or
    /// another upload or a removal came first.
    /// </summary>
    Task<AvatarState?> CompleteAvatarAsync(
        Guid userId,
        string pendingKey,
        string avatarKey,
        CancellationToken cancellationToken = default);

    /// <summary>Marks the pending upload Rejected, only while it is still <paramref name="pendingKey"/>.</summary>
    Task<bool> RejectAvatarAsync(
        Guid userId,
        string pendingKey,
        CancellationToken cancellationToken = default);

    /// <summary>Clears every avatar column. Returns the state before, or null when the user doesn't exist.</summary>
    Task<AvatarState?> RemoveAvatarAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Every user with a Pending upload, at most <paramref name="max"/>, for the sweep.</summary>
    Task<IReadOnlyList<AvatarState>> ListPendingAsync(int max, CancellationToken cancellationToken = default);
}
