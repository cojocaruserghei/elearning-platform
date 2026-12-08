using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Queries.GetExternalProviders;

/// <summary>023 FR-001: which external sign-in providers are configured. Anyone may ask.</summary>
public sealed record GetExternalProvidersQuery : IRequest<GetExternalProvidersResult>;
