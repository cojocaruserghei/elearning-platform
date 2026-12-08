using EducationPlatform.Api.Endpoints.Catalog.DTO;
using EducationPlatform.Api.Services;
using EducationPlatform.Application.Catalog.Models;
using EducationPlatform.Application.Catalog.UseCases.Queries.GetCatalogCourses;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Catalog;

/// <summary>006 User Story 1: anyone can list the Published courses.</summary>
public sealed class GetCatalogCoursesEndpoint(ISender sender)
    : Endpoint<GetCatalogCoursesRequest, CatalogCourseListResponse>
{
    public const string RouteTemplate = "/api/catalog/courses";

    public override void Configure()
    {
        Get(RouteTemplate);

        // 006 FR-001: readable without a token (plan, Complexity Tracking).
        AllowAnonymous();
        Options(builder => builder.RequireRateLimiting(CatalogRateLimiting.PolicyName));
    }

    public override async Task HandleAsync(
        GetCatalogCoursesRequest request,
        CancellationToken ct)
    {
        var sort = ParseSort(request.Sort);

        if (ValidationFailed)
        {
            await Send.ErrorsAsync(cancellation: ct);
            return;
        }

        var result = await sender.Send(
            new GetCatalogCoursesQuery(request.PageNumber, request.PageSize, request.Search, sort),
            ct);

        await Send.OkAsync(CatalogCourseListResponse.From(result.Page), ct);
    }

    /// <summary>
    /// "next", "newest" or "oldest", case ignored; missing means next session. Anything else is a validation
    /// error (020 contracts/catalog-list-api.md).
    /// </summary>
    private CatalogSort ParseSort(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return CatalogSort.NextSession;
        }

        switch (value.Trim().ToLowerInvariant())
        {
            case "next":
                return CatalogSort.NextSession;
            case "newest":
                return CatalogSort.Newest;
            case "oldest":
                return CatalogSort.Oldest;
            default:
                AddError(r => r.Sort!, $"'{value}' is not a catalog order.");
                return CatalogSort.NextSession;
        }
    }
}
