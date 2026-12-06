using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Profiles.Interfaces;
using EducationPlatform.Application.Profiles.Models;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.UnitTests.Application.Profiles;

/// <summary>A stored user as <see cref="FakeUserProfileStore"/> keeps it.</summary>
internal sealed class StoredProfile(Guid id)
{
    public Guid Id { get; } = id;

    public string DisplayName { get; set; } = "Ana Popescu";

    public string Email { get; set; } = "ana@example.test";

    public string? Bio { get; set; }

    public string? PreferredLanguage { get; set; }

    public string? AvatarKey { get; set; }

    public string? PendingAvatarKey { get; set; }

    public AvatarScanStatus? AvatarStatus { get; set; }

    public AvatarState State => new(Id, AvatarKey, PendingAvatarKey, AvatarStatus);
}

/// <summary>An in-memory <see cref="IUserProfileStore"/> with the same rules as the EF store.</summary>
internal sealed class FakeUserProfileStore : IUserProfileStore
{
    public Dictionary<Guid, StoredProfile> Users { get; } = [];

    public StoredProfile Add(Guid? id = null)
    {
        var user = new StoredProfile(id ?? Guid.NewGuid());
        Users[user.Id] = user;
        return user;
    }

    public Task<UserProfile?> GetAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Users.TryGetValue(userId, out var user)
            ? new UserProfile(user.Id, user.DisplayName, user.Email, user.AvatarKey, user.AvatarStatus, user.Bio,
                user.PreferredLanguage, DateTimeOffset.UnixEpoch, ["Student"], true)
            : null);

    public Task<LimitedUserProfile?> GetLimitedAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Users.TryGetValue(userId, out var user)
            ? new LimitedUserProfile(user.Id, user.DisplayName, user.AvatarKey, user.Bio)
            : null);

    public Task<bool> UpdateDetailsAsync(
        Guid userId,
        string displayName,
        string? bio,
        string? preferredLanguage,
        CancellationToken cancellationToken = default)
    {
        if (!Users.TryGetValue(userId, out var user))
        {
            return Task.FromResult(false);
        }

        user.DisplayName = displayName;
        user.Bio = bio;
        user.PreferredLanguage = preferredLanguage;
        return Task.FromResult(true);
    }

    public Task<AvatarState?> GetAvatarStateAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Users.TryGetValue(userId, out var user) ? user.State : null);

    public Task<AvatarState?> StartAvatarUploadAsync(
        Guid userId,
        string pendingAvatarKey,
        CancellationToken cancellationToken = default)
    {
        if (!Users.TryGetValue(userId, out var user))
        {
            return Task.FromResult<AvatarState?>(null);
        }

        var before = user.State;
        user.PendingAvatarKey = pendingAvatarKey;
        user.AvatarStatus = AvatarScanStatus.Pending;
        return Task.FromResult<AvatarState?>(before);
    }

    public Task<AvatarState?> CompleteAvatarAsync(
        Guid userId,
        string pendingAvatarKey,
        string avatarKey,
        CancellationToken cancellationToken = default)
    {
        if (!Users.TryGetValue(userId, out var user) || user.PendingAvatarKey != pendingAvatarKey)
        {
            return Task.FromResult<AvatarState?>(null);
        }

        var before = user.State;
        user.AvatarKey = avatarKey;
        user.PendingAvatarKey = null;
        user.AvatarStatus = AvatarScanStatus.Clean;
        return Task.FromResult<AvatarState?>(before);
    }

    public Task<bool> RejectAvatarAsync(
        Guid userId,
        string pendingAvatarKey,
        CancellationToken cancellationToken = default)
    {
        if (!Users.TryGetValue(userId, out var user) || user.PendingAvatarKey != pendingAvatarKey)
        {
            return Task.FromResult(false);
        }

        user.PendingAvatarKey = null;
        user.AvatarStatus = AvatarScanStatus.Rejected;
        return Task.FromResult(true);
    }

    public Task<AvatarState?> RemoveAvatarAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (!Users.TryGetValue(userId, out var user))
        {
            return Task.FromResult<AvatarState?>(null);
        }

        var before = user.State;
        user.AvatarKey = null;
        user.PendingAvatarKey = null;
        user.AvatarStatus = null;
        return Task.FromResult<AvatarState?>(before);
    }

    public Task<IReadOnlyList<AvatarState>> ListPendingAsync(int max, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AvatarState>>(
            [.. Users.Values.Where(user => user.PendingAvatarKey is not null).Take(max).Select(user => user.State)]);
}

/// <summary>Counts saves; each queued exception is thrown by one save, in order.</summary>
internal sealed class CountingUnitOfWork : IUnitOfWork
{
    public Queue<Exception> Failures { get; } = new();

    public int Saves { get; private set; }

    public int Discards { get; private set; }

    public CountingUnitOfWork FailNext(int times = 1)
    {
        for (var i = 0; i < times; i++)
        {
            Failures.Enqueue(new ConcurrencyConflictException(new InvalidOperationException("conflict")));
        }

        return this;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (Failures.TryDequeue(out var failure))
        {
            throw failure;
        }

        Saves++;
        return Task.FromResult(1);
    }

    /// <summary>Runs on <see cref="DiscardChanges"/>, to undo what the fake store changed.</summary>
    public Action? OnDiscard { get; set; }

    public void DiscardChanges()
    {
        Discards++;
        OnDiscard?.Invoke();
    }

    public Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> work,
        CancellationToken cancellationToken = default) =>
        work(cancellationToken);
}
