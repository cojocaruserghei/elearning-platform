using MediatR;

namespace EducationPlatform.Application.Profiles.UseCases.Commands.UpdateMyProfile;

public sealed record UpdateMyProfileCommand(
    string DisplayName,
    string? Bio,
    string? PreferredLanguage) : IRequest<UpdateMyProfileResult>;
