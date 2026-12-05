using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Notifications.Services;

/// <summary>
/// Saves a user's email choice (US4): creates the row on the first change, else updates it. When two
/// first changes race, the loser re-reads the row the other created and updates it.
/// </summary>
public static class EmailPreferenceWriter
{
    public static async Task SaveAsync(
        INotificationPreferencesRepository preferences,
        IUnitOfWork unitOfWork,
        Guid userId,
        bool enabled,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var existing = await preferences.GetAsync(userId, cancellationToken);
        if (existing is not null)
        {
            existing.SetEmailNotifications(enabled, now);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return;
        }

        await preferences.AddAsync(NotificationPreferences.Create(userId, enabled, now), cancellationToken);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException exception)
            when (exception.ConstraintName == NotificationConstraints.PreferencesPrimaryKey)
        {
            unitOfWork.DiscardChanges();

            var created = await preferences.GetAsync(userId, cancellationToken)
                ?? throw new InvalidOperationException("The preferences row vanished after a duplicate insert.", exception);

            created.SetEmailNotifications(enabled, now);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
