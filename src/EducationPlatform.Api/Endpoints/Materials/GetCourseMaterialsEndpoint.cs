using EducationPlatform.Api.Endpoints.Materials.DTO;
using EducationPlatform.Application.Courses.Materials.UseCases.Queries.GetCourseMaterials;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Materials;

/// <summary><c>GET /api/courses/{courseId}/materials</c> (spec 012 US2).</summary>
public sealed class GetCourseMaterialsEndpoint(ISender sender) : EndpointWithoutRequest<GetCourseMaterialsResponse>
{
    public override void Configure()
    {
        Get("/api/courses/{CourseId:guid}/materials");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(new GetCourseMaterialsQuery(Route<Guid>("CourseId")), ct);
        if (!result.Succeeded)
        {
            await CourseContentProblems.NotFoundAsync(HttpContext, ct);
            return;
        }

        await Send.OkAsync(
            new GetCourseMaterialsResponse(
                result.Materials.Select(MaterialResponse.From).ToList(),
                result.Usage is null ? null : new MaterialUsageResponse(result.Usage.UsedBytes, result.Usage.QuotaBytes)),
            ct);
    }
}
