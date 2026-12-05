using EducationPlatform.Api.Endpoints.Catalog.DTO;
using EducationPlatform.Api.Services;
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
        var result = await sender.Send(
            new GetCatalogCoursesQuery(request.PageNumber, request.PageSize),
            ct);

        await Send.OkAsync(CatalogCourseListResponse.From(result.Page), ct);
    }
}
