using EducationPlatform.Application.Courses.Materials.UseCases.Commands.DeleteCourseMaterial;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Materials;

/// <summary><c>DELETE /api/courses/{courseId}/materials/{materialId}</c> (spec 012 US3).</summary>
public sealed class DeleteCourseMaterialEndpoint(ISender sender) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Delete("/api/courses/{CourseId:guid}/materials/{MaterialId:guid}");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(
            new DeleteCourseMaterialCommand(Route<Guid>("CourseId"), Route<Guid>("MaterialId")),
            ct);

        switch (result.Error)
        {
            case null:
                await Send.NoContentAsync(ct);
                return;
            case DeleteCourseMaterialError.NotFound:
                await CourseContentProblems.NotFoundAsync(HttpContext, ct);
                return;
            case DeleteCourseMaterialError.Forbidden:
                await CourseContentProblems.ForbiddenAsync(HttpContext, ct);
                return;
            case DeleteCourseMaterialError.CourseArchived:
                await CourseContentProblems.CourseArchivedAsync(HttpContext, ct);
                return;
            default:
                throw new InvalidOperationException($"Unexpected delete material error: {result.Error}");
        }
    }
}
