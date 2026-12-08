using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Api.Services;
using EducationPlatform.Application.Courses.Covers;
using EducationPlatform.Application.Courses.Covers.UseCases.Queries.GetPublicCourseCover;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Courses;

/// <summary>
/// <c>GET /api/public/course-covers/{courseId}/{coverId}/{size}</c> (019 research R5): a Published course's
/// current cover, anonymous and cacheable. Anything else is 404 with <c>no-store</c>.
/// </summary>
public sealed class GetPublicCourseCoverEndpoint(ISender sender, CourseCoverOptions options)
    : Endpoint<GetPublicCourseCoverRequest>
{
    public override void Configure()
    {
        Get(CourseCoverUrls.PublicPathPrefix + "/{courseId:guid}/{coverId:guid}/{size}");

        // 019 FR-011: covers of Published courses load for visitors (plan, Complexity Tracking).
        AllowAnonymous();
        Options(builder => builder.RequireRateLimiting(CourseCoverRateLimiting.PolicyName));
    }

    public override async Task HandleAsync(GetPublicCourseCoverRequest req, CancellationToken ct)
    {
        var result = await sender.Send(new GetPublicCourseCoverQuery(req.CourseId, req.CoverId, req.Size), ct);
        if (!result.Succeeded)
        {
            HttpContext.Response.Headers.CacheControl = "no-store";
            await Send.NotFoundAsync(ct);
            return;
        }

        // A cover's URL never changes its content: a new cover gets a new ID (FR-012).
        HttpContext.Response.Headers.CacheControl = $"public, max-age={options.PublicCacheSeconds}, immutable";
        HttpContext.Response.Headers.ETag = $"\"{req.CoverId:D}-{CourseCoverUrls.SizeName(result.Size!.Value)}\"";

        await using var content = result.Content!;
        await Send.StreamAsync(content, contentType: CourseCoverRules.ContentType, cancellation: ct);
    }
}
