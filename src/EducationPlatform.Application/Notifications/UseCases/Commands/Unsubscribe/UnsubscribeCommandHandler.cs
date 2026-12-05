using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Services;
using MediatR;

namespace EducationPlatform.Application.Notifications.UseCases.Commands.Unsubscribe;

/// <summary>
/// US4: turns optional emails off for the token's user, without logging in (FR-006, research R9, R10).
/// Already off, or a user who no longer exists, is a success, so the result never says whether a user
/// exists. There is no validator: every bad token, including a missing one, gets the same
/// <see cref="UnsubscribeError.InvalidToken"/>.
/// </summary>
public sealed class UnsubscribeCommandHandler(
    IUnsubscribeLinks links,
    IRecipientDirectory directory,
    INotificationPreferencesRepository preferences,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<UnsubscribeCommand, UnsubscribeResult>
{
    public async Task<UnsubscribeResult> Handle(UnsubscribeCommand request, CancellationToken cancellationToken)
    {
        var userId = string.IsNullOrEmpty(request.Token) ? null : links.Verify(request.Token);
        if (userId is null)
        {
            return UnsubscribeResult.Failure(UnsubscribeError.InvalidToken);
        }

        if (!await directory.ExistsAsync(userId.Value, cancellationToken))
        {
            return UnsubscribeResult.Success();
        }

        await EmailPreferenceWriter.SaveAsync(
            preferences,
            unitOfWork,
            userId.Value,
            enabled: false,
            timeProvider.GetUtcNow(),
            cancellationToken);

        return UnsubscribeResult.Success();
    }
}
