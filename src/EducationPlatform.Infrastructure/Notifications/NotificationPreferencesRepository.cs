using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.Infrastructure.Notifications;

public sealed class NotificationPreferencesRepository(EducationPlatformDbContext dbContext)
    : INotificationPreferencesRepository
{
    public Task<NotificationPreferences?> GetAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.NotificationPreferences
            .SingleOrDefaultAsync(preferences => preferences.UserId == userId, cancellationToken);

    public async Task AddAsync(NotificationPreferences preferences, CancellationToken cancellationToken = default)
    {
        await dbContext.NotificationPreferences.AddAsync(preferences, cancellationToken);
    }
}
