using EducationPlatform.Api.Endpoints.Catalog.DTO;
using EducationPlatform.Api.Services;
using EducationPlatform.Application.Catalog.UseCases.Queries.GetCatalogCourse;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Catalog;

/// <summary>006 User Story 2: anyone can open a Published course and its public schedule.</summary>
public sealed class GetCatalogCourseEndpoint(ISender sender)
    : Endpoint<GetCatalogCourseRequest, CatalogCourseDetailsResponse>
{
    public const string RouteTemplate = "/api/catalog/courses/{id:guid}";

    public override void Configure()
    {
        Get(RouteTemplate);

        // 006 FR-001: readable without a token (plan, Complexity Tracking).
        AllowAnonymous();
        Options(builder => builder.RequireRateLimiting(CatalogRateLimiting.PolicyName));
    }

    public override async Task HandleAsync(
        GetCatalogCourseRequest request,
        CancellationToken ct)
    {
        var result = await sender.Send(new GetCatalogCourseQuery(request.Id), ct);

        if (result.Succeeded)
        {
            await Send.OkAsync(CatalogCourseDetailsResponse.From(result.Course!), ct);
            return;
        }

        switch (result.Error)
        {
            // FR-006: unknown, Draft and Archived all get the same 404.
            case GetCatalogCourseError.NotFound:
                await Send.NotFoundAsync(ct);
                return;

            default:
                throw new InvalidOperationException(
                    $"Unexpected catalog error: {result.Error}.");
        }
    }
}
