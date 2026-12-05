using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Services;
using MediatR;

namespace EducationPlatform.Application.Notifications.UseCases.Commands.UpdateNotificationPreferences;

/// <summary>US4: sets the caller's email choice and when it was made (FR-005).</summary>
public sealed class UpdateNotificationPreferencesCommandHandler(
    ICurrentUser currentUser,
    INotificationPreferencesRepository preferences,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<UpdateNotificationPreferencesCommand, UpdateNotificationPreferencesResult>
{
    public async Task<UpdateNotificationPreferencesResult> Handle(
        UpdateNotificationPreferencesCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return UpdateNotificationPreferencesResult.Failure(UpdateNotificationPreferencesError.Forbidden);
        }

        await EmailPreferenceWriter.SaveAsync(
            preferences,
            unitOfWork,
            currentUser.UserId.Value,
            request.EmailNotificationsEnabled!.Value,
            timeProvider.GetUtcNow(),
            cancellationToken);

        return UpdateNotificationPreferencesResult.Success();
    }
}
