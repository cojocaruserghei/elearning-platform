using EducationPlatform.Application.Notifications;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.Infrastructure.Notifications;

/// <summary>
/// Active users with their email choice, in one query (research R3). A missing preferences row means
/// optional emails are on. The preferred language is null until 014 adds it.
/// </summary>
public sealed class RecipientDirectory(EducationPlatformDbContext dbContext) : IRecipientDirectory
{
    public async Task<IReadOnlyList<Recipient>> GetActiveRecipientsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        if (userIds.Count == 0)
        {
            return [];
        }

        var ids = userIds.Distinct().ToList();

        var rows = await (
                from user in dbContext.Users.AsNoTracking()
                where ids.Contains(user.Id) && user.IsActive
                join preferences in dbContext.NotificationPreferences.AsNoTracking()
                    on user.Id equals preferences.UserId into userPreferences
                from preferences in userPreferences.DefaultIfEmpty()
                select new
                {
                    user.Id,
                    user.Email,
                    user.DisplayName,
                    user.PreferredLanguage,
                    EmailNotificationsEnabled = preferences == null || preferences.EmailNotificationsEnabled
                })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new Recipient(
                row.Id,
                row.Email ?? string.Empty,
                row.DisplayName,
                row.PreferredLanguage,
                row.EmailNotificationsEnabled))
            .ToList();
    }

    public Task<bool> ExistsAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.Users.AnyAsync(user => user.Id == userId, cancellationToken);
}
