using EducationPlatform.Application.Identity.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Queries.GetExternalProviders;

public sealed class GetExternalProvidersQueryHandler(IExternalSignInProviders providers)
    : IRequestHandler<GetExternalProvidersQuery, GetExternalProvidersResult>
{
    public Task<GetExternalProvidersResult> Handle(
        GetExternalProvidersQuery request,
        CancellationToken cancellationToken) =>
        Task.FromResult(new GetExternalProvidersResult(providers.Configured));
}
