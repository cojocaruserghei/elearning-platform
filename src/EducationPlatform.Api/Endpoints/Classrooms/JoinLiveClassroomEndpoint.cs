using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.JoinLiveClassroom;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace EducationPlatform.Api.Endpoints.Classrooms;

public sealed class JoinLiveClassroomEndpoint(ISender sender)
    : EndpointWithoutRequest
{
    public override void Configure()
    {
        Post("/api/classrooms/{ClassroomId:guid}/join");

        Roles("Admin", "Teacher", "Student");

        Description(options => options
            .WithSummary("Join a live classroom")
            .WithDescription(
                "Generates a short-lived LiveKit access token for an authorized participant."));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var classroomId = Route<Guid>("ClassroomId");

        var result = await sender.Send(
            new JoinLiveClassroomCommand(classroomId), ct);

        if (!result.IsSuccess)
        {
            switch (result.Error)
            {
                case JoinLiveClassroomError.Forbidden:
                    HttpContext.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return;

                case JoinLiveClassroomError.NotFound:
                    HttpContext.Response.StatusCode = StatusCodes.Status404NotFound;
                    return;

                case JoinLiveClassroomError.ClassroomClosed:
                    HttpContext.Response.StatusCode = StatusCodes.Status409Conflict;

                    await HttpContext.Response.WriteAsJsonAsync(
                        new { Error = "The classroom is closed." }, ct);
                    return;

                default:
                    HttpContext.Response.StatusCode =
                        StatusCodes.Status500InternalServerError;
                    return;
            }
        }

        HttpContext.Response.StatusCode = StatusCodes.Status200OK;

        await HttpContext.Response.WriteAsJsonAsync(result.Connection, ct);
    }
}
