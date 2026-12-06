using MediatR;

namespace EducationPlatform.Application.Profiles.UseCases.Queries.GetMyProfile;

public sealed record GetMyProfileQuery : IRequest<GetMyProfileResult>;
