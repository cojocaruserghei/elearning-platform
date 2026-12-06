namespace EducationPlatform.Application.Profiles.UseCases.Commands.UpdateMyProfile;

public sealed record UpdateMyProfileResult(bool Succeeded, UpdateMyProfileError? Error)
{
    public static UpdateMyProfileResult Success() => new(true, null);

    public static UpdateMyProfileResult Failure(UpdateMyProfileError error) => new(false, error);
}
