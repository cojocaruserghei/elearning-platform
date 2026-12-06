using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Courses.Materials.Jobs;
using EducationPlatform.Application.Profiles.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Profiles.UseCases.Commands.RemoveMyAvatar;

/// <summary>
/// Clears the avatar and any pending upload; their files are deleted in the background (research R14).
/// Succeeds when there is no avatar too.
/// </summary>
public sealed class RemoveMyAvatarCommandHandler(
    ICurrentUser currentUser,
    IUserProfileStore profiles,
    IJobScheduler jobScheduler,
    IUnitOfWork unitOfWork)
    : IRequestHandler<RemoveMyAvatarCommand, RemoveMyAvatarResult>
{
    private const int Attempts = 2;

    public async Task<RemoveMyAvatarResult> Handle(RemoveMyAvatarCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return RemoveMyAvatarResult.Failure(RemoveMyAvatarError.NotFound);
        }

        for (var attempt = 1; ; attempt++)
        {
            var before = await profiles.RemoveAvatarAsync(userId, cancellationToken);
            if (before is null)
            {
                return RemoveMyAvatarResult.Failure(RemoveMyAvatarError.NotFound);
            }

            foreach (var key in new[] { before.AvatarKey, before.PendingAvatarKey })
            {
                if (!string.IsNullOrEmpty(key))
                {
                    jobScheduler.Enqueue(new DeleteStoredFileJob(key));
                }
            }

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return RemoveMyAvatarResult.Success();
            }
            catch (ConcurrencyConflictException) when (attempt < Attempts)
            {
                unitOfWork.DiscardChanges();
            }
        }
    }
}
