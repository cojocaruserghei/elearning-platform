namespace EducationPlatform.Application.Profiles.UseCases.Commands.RemoveMyAvatar;

public sealed record RemoveMyAvatarResult(bool Succeeded, RemoveMyAvatarError? Error)
{
    public static RemoveMyAvatarResult Success() => new(true, null);

    public static RemoveMyAvatarResult Failure(RemoveMyAvatarError error) => new(false, error);
}
