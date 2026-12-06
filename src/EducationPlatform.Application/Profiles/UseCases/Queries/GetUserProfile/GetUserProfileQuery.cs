using MediatR;

namespace EducationPlatform.Application.Profiles.UseCases.Queries.GetUserProfile;

/// <summary>Another user's profile, as much of it as the caller may see (014 US2, US3, research R6).</summary>
public sealed record GetUserProfileQuery(Guid UserId) : IRequest<GetUserProfileResult>;
