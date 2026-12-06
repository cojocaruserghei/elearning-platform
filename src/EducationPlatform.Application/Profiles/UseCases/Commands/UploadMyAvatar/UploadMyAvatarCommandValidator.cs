using FluentValidation;

namespace EducationPlatform.Application.Profiles.UseCases.Commands.UploadMyAvatar;

/// <summary>The size and type checks need the file's bytes and are in the handler (contracts/profiles-api.md).</summary>
public sealed class UploadMyAvatarCommandValidator : AbstractValidator<UploadMyAvatarCommand>
{
    public UploadMyAvatarCommandValidator()
    {
        RuleFor(command => command.Content).NotNull();
    }
}
