using EducationPlatform.Api.Endpoints.Identity.DTO;
using EducationPlatform.Application.Identity.UseCases.Queries.GetExternalProviders;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Identity;

/// <summary>023 FR-001: which external sign-in providers are configured, for the sign-in pages.</summary>
public sealed class GetExternalProvidersEndpoint(ISender sender)
    : EndpointWithoutRequest<ExternalProvidersResponse>
{
    public override void Configure()
    {
        Get("/api/identity/external-providers");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(new GetExternalProvidersQuery(), ct);

        await Send.OkAsync(new ExternalProvidersResponse(result.Providers), ct);
    }
}
