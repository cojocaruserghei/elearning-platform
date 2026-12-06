using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Profiles.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Profiles.UseCases.Commands.UpdateMyProfile;

/// <summary>
/// Saves the caller's display name, bio and language (US1 AC2, research R11). A concurrent avatar change
/// only touches other columns, so a lost race is retried once on fresh data.
/// </summary>
public sealed class UpdateMyProfileCommandHandler(
    ICurrentUser currentUser,
    IUserProfileStore profiles,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateMyProfileCommand, UpdateMyProfileResult>
{
    private const int Attempts = 2;

    public async Task<UpdateMyProfileResult> Handle(UpdateMyProfileCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return UpdateMyProfileResult.Failure(UpdateMyProfileError.NotFound);
        }

        for (var attempt = 1; ; attempt++)
        {
            if (!await profiles.UpdateDetailsAsync(
                    userId,
                    request.DisplayName.Trim(),
                    ProfileRules.NormalizeBio(request.Bio),
                    request.PreferredLanguage,
                    cancellationToken))
            {
                return UpdateMyProfileResult.Failure(UpdateMyProfileError.NotFound);
            }

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return UpdateMyProfileResult.Success();
            }
            catch (ConcurrencyConflictException) when (attempt < Attempts)
            {
                unitOfWork.DiscardChanges();
            }
        }
    }
}
