using EducationPlatform.Application.Catalog.DTO;

namespace EducationPlatform.Api.Endpoints.Catalog.DTO;

/// <summary>
/// One public schedule row: no description, change reason or live classroom ID (006 FR-005).
/// </summary>
public sealed record CatalogSessionResponse(
    Guid Id,
    string Title,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Status)
{
    public static CatalogSessionResponse From(CatalogSession session) =>
        new(
            session.Id,
            session.Title,
            session.StartsAt,
            session.EndsAt,
            session.Status.ToString());
}
