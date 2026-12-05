using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Queries.GetCurrentUser;

public sealed record GetCurrentUserQuery : IRequest<GetCurrentUserResult>;
