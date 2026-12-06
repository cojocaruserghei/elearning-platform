using EducationPlatform.Api.Endpoints.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.WatchLiveClassroom;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.LiveClassrooms;

/// <summary>016 US3: a hidden, subscribe-only pass for an Admin (contracts/classroom-watch-api.md).</summary>
public sealed class WatchLiveClassroomEndpoint(ISender sender)
    : Endpoint<ClassroomRequest, WatchLiveClassroomResponse>
{
    public override void Configure()
    {
        Post("/api/classrooms/{ClassroomId:guid}/watch");
        Policies("AdminOnly");
    }

    public override async Task HandleAsync(ClassroomRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new WatchLiveClassroomCommand(request.ClassroomId), ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case WatchLiveClassroomError.Forbidden:
                    await ClassroomProblems.SendForbiddenAsync(HttpContext, ct);
                    return;

                case WatchLiveClassroomError.NotFound:
                    await ClassroomProblems.SendNotFoundAsync(HttpContext, ct);
                    return;

                case WatchLiveClassroomError.ClassroomClosed:
                    await ClassroomProblems.SendClosedAsync(HttpContext, ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected watch classroom error: {result.Error}");
            }
        }

        var watch = result.Watch!;

        await Send.OkAsync(
            new WatchLiveClassroomResponse(
                watch.Connection.ServerUrl,
                watch.Connection.AccessToken,
                watch.Connection.ExpiresAt,
                watch.ClassroomId,
                watch.CourseId,
                watch.SessionId,
                watch.CourseTitle,
                watch.SessionTitle,
                watch.StartedAt),
            ct);
    }
}
