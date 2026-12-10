using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.UseCases.Queries.GetCourseTeacherClashes;
using FastEndpoints;
using MediatR;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.Api.Endpoints.Courses;

/// <summary>027 FR-016: the clash warning shown before an Admin confirms a teacher change.</summary>
public sealed class GetCourseTeacherClashesEndpoint(ISender sender)
    : Endpoint<GetCourseTeacherClashesRequest, GetCourseTeacherClashesResponse>
{
    public override void Configure()
    {
        Get("/api/courses/{id:guid}/teacher-clashes");
        Policies("AdminOnly");
    }

    public override async Task HandleAsync(GetCourseTeacherClashesRequest req, CancellationToken ct)
    {
        var result = await sender.Send(new GetCourseTeacherClashesQuery(req.Id, req.TeacherId), ct);

        if (result.Succeeded)
        {
            await Send.OkAsync(GetCourseTeacherClashesResponse.From(result.Items!), ct);
            return;
        }

        switch (result.Error)
        {
            case GetCourseTeacherClashesError.Forbidden:
                await Send.ForbiddenAsync(ct);
                return;

            case GetCourseTeacherClashesError.NotFound:
                await Send.NotFoundAsync(ct);
                return;

            case GetCourseTeacherClashesError.InvalidTeacher:
                HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
                await HttpContext.Response.WriteAsJsonAsync(
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status400BadRequest,
                        Title = "Schedule clashes cannot be checked.",
                        Detail = "The selected teacher does not exist, is inactive, or does not have the Teacher role."
                    },
                    ct);
                return;

            default:
                throw new InvalidOperationException($"Unexpected teacher clashes error: {result.Error}.");
        }
    }
}
