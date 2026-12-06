using EducationPlatform.Api.Endpoints.Materials.DTO;
using EducationPlatform.Application.Courses.Materials.UseCases.Queries.GetMaterialDownload;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Materials;

/// <summary>
/// <c>GET /api/courses/{courseId}/materials/{materialId}/download</c> (spec 012 US2, research R9). The
/// signed URL is returned, never logged. It is sent as <see cref="Uri.AbsoluteUri"/>: <c>ToString()</c> would
/// unescape the signed query (spaces and quotes in the file name) and break it.
/// </summary>
public sealed class GetMaterialDownloadEndpoint(ISender sender) : EndpointWithoutRequest<MaterialDownloadResponse>
{
    public override void Configure()
    {
        Get("/api/courses/{CourseId:guid}/materials/{MaterialId:guid}/download");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(
            new GetMaterialDownloadQuery(Route<Guid>("CourseId"), Route<Guid>("MaterialId")),
            ct);

        switch (result.Error)
        {
            case null:
                await Send.OkAsync(new MaterialDownloadResponse(result.Link!.Url.AbsoluteUri, result.Link.ExpiresAt), ct);
                return;

            case GetMaterialDownloadError.NotFound:
                await CourseContentProblems.NotFoundAsync(HttpContext, ct);
                return;

            case GetMaterialDownloadError.NotAvailable:
                await CourseContentProblems.SendAsync(
                    HttpContext,
                    StatusCodes.Status409Conflict,
                    "NotAvailable",
                    "Material is not available.",
                    "The file is still being scanned or was rejected.",
                    ct);
                return;

            default:
                throw new InvalidOperationException($"Unexpected material download error: {result.Error}");
        }
    }
}
