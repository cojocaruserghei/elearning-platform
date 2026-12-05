using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Queries.GetUser;

public sealed record GetUserQuery(
    Guid UserId) : IRequest<GetUserResult>;
