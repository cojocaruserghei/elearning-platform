using MediatR;

namespace EducationPlatform.Application.Profiles.UseCases.Commands.RemoveMyAvatar;

public sealed record RemoveMyAvatarCommand : IRequest<RemoveMyAvatarResult>;
