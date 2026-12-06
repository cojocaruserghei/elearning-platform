using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Profiles.UseCases.Commands.UploadMyAvatar;

public sealed record UploadMyAvatarResult(bool Succeeded, AvatarScanStatus? AvatarStatus, UploadMyAvatarError? Error)
{
    public static UploadMyAvatarResult Success() => new(true, AvatarScanStatus.Pending, null);

    public static UploadMyAvatarResult Failure(UploadMyAvatarError error) => new(false, null, error);
}
