namespace EducationPlatform.Application.Profiles.UseCases.Commands.ChangeMyPassword;

public enum ChangeMyPasswordError
{
    WrongPassword,

    /// <summary>An Identity password validator refused it; the messages are in the result.</summary>
    Rejected,
    NotFound
}
