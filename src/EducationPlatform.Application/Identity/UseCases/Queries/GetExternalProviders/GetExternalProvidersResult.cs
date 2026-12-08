namespace EducationPlatform.Application.Identity.UseCases.Queries.GetExternalProviders;

/// <summary>Provider names from <see cref="ExternalLoginProviders"/>; empty when none is configured.</summary>
public sealed record GetExternalProvidersResult(IReadOnlyList<string> Providers);
