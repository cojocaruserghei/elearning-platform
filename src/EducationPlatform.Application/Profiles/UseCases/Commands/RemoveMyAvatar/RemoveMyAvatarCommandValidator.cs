using FluentValidation;

namespace EducationPlatform.Application.Profiles.UseCases.Commands.RemoveMyAvatar;

/// <summary>The command has no input; the validator keeps the use-case folder complete.</summary>
public sealed class RemoveMyAvatarCommandValidator : AbstractValidator<RemoveMyAvatarCommand>;
