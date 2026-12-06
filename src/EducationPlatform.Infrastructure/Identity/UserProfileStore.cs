using EducationPlatform.Application.Profiles.Interfaces;
using EducationPlatform.Application.Profiles.Models;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.Infrastructure.Identity;

/// <summary>
/// The profile columns of <see cref="ApplicationUser"/> (spec 014 research R1). Each write changes the
/// tracked user and its <c>ConcurrencyStamp</c>, Identity's concurrency token, so two writers can't
/// overwrite each other; the caller saves.
/// </summary>
public sealed class UserProfileStore(EducationPlatformDbContext dbContext) : IUserProfileStore
{
    public async Task<UserProfile?> GetAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .Where(candidate => candidate.Id == userId)
            .Select(candidate => new
            {
                candidate.Id,
                candidate.DisplayName,
                candidate.Email,
                candidate.AvatarKey,
                candidate.AvatarScanStatus,
                candidate.Bio,
                candidate.PreferredLanguage,
                candidate.CreatedAt,
                candidate.IsActive,
                Roles = (
                    from userRole in dbContext.UserRoles
                    join role in dbContext.Roles on userRole.RoleId equals role.Id
                    where userRole.UserId == candidate.Id
                    select role.Name).ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        return user is null
            ? null
            : new UserProfile(
                user.Id,
                user.DisplayName,
                user.Email ?? string.Empty,
                user.AvatarKey,
                user.AvatarScanStatus,
                user.Bio,
                user.PreferredLanguage,
                user.CreatedAt,
                user.Roles.Where(role => role is not null).Select(role => role!).Order(StringComparer.Ordinal).ToArray(),
                user.IsActive);
    }

    public Task<LimitedUserProfile?> GetLimitedAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.Users
            .AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => new LimitedUserProfile(user.Id, user.DisplayName, user.AvatarKey, user.Bio))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<bool> UpdateDetailsAsync(
        Guid userId,
        string displayName,
        string? bio,
        string? preferredLanguage,
        CancellationToken cancellationToken = default)
    {
        var user = await FindAsync(userId, cancellationToken);
        if (user is null)
        {
            return false;
        }

        user.DisplayName = displayName;
        user.Bio = bio;
        user.PreferredLanguage = preferredLanguage;
        Touch(user);
        return true;
    }

    public Task<AvatarState?> GetAvatarStateAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.Users
            .AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => new AvatarState(user.Id, user.AvatarKey, user.PendingAvatarKey, user.AvatarScanStatus))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<AvatarState?> StartAvatarUploadAsync(
        Guid userId,
        string pendingKey,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(pendingKey);

        var user = await FindAsync(userId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var before = StateOf(user);
        user.PendingAvatarKey = pendingKey;
        user.AvatarScanStatus = AvatarScanStatus.Pending;
        Touch(user);
        return before;
    }

    public async Task<AvatarState?> CompleteAvatarAsync(
        Guid userId,
        string pendingKey,
        string avatarKey,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(avatarKey);

        var user = await FindAsync(userId, cancellationToken);
        if (user is null || user.PendingAvatarKey != pendingKey)
        {
            return null;
        }

        var before = StateOf(user);
        user.AvatarKey = avatarKey;
        user.PendingAvatarKey = null;
        user.AvatarScanStatus = AvatarScanStatus.Clean;
        Touch(user);
        return before;
    }

    public async Task<bool> RejectAvatarAsync(
        Guid userId,
        string pendingKey,
        CancellationToken cancellationToken = default)
    {
        var user = await FindAsync(userId, cancellationToken);
        if (user is null || user.PendingAvatarKey != pendingKey)
        {
            return false;
        }

        user.PendingAvatarKey = null;
        user.AvatarScanStatus = AvatarScanStatus.Rejected;
        Touch(user);
        return true;
    }

    public async Task<AvatarState?> RemoveAvatarAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await FindAsync(userId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var before = StateOf(user);
        user.AvatarKey = null;
        user.PendingAvatarKey = null;
        user.AvatarScanStatus = null;
        Touch(user);
        return before;
    }

    public async Task<IReadOnlyList<AvatarState>> ListPendingAsync(int max, CancellationToken cancellationToken = default) =>
        await dbContext.Users
            .AsNoTracking()
            .Where(user => user.AvatarScanStatus == AvatarScanStatus.Pending && user.PendingAvatarKey != null)
            .OrderBy(user => user.Id)
            .Take(max)
            .Select(user => new AvatarState(user.Id, user.AvatarKey, user.PendingAvatarKey, user.AvatarScanStatus))
            .ToListAsync(cancellationToken);

    private Task<ApplicationUser?> FindAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.Users.SingleOrDefaultAsync(user => user.Id == userId, cancellationToken);

    private static AvatarState StateOf(ApplicationUser user) =>
        new(user.Id, user.AvatarKey, user.PendingAvatarKey, user.AvatarScanStatus);

    // A new stamp per write, as UserManager does, so a concurrent writer's save fails.
    private static void Touch(ApplicationUser user) =>
        user.ConcurrencyStamp = Guid.NewGuid().ToString();
}
