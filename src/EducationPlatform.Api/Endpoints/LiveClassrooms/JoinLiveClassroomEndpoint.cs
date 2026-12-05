using EducationPlatform.Api.Endpoints.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.UseCases.Commands.JoinLiveClassroom;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.LiveClassrooms;

public sealed class JoinLiveClassroomEndpoint(ISender sender)
    : Endpoint<ClassroomRequest, JoinLiveClassroomResponse>
{
    public override void Configure()
    {
        Post("/api/classrooms/{ClassroomId:guid}/join");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(ClassroomRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new JoinLiveClassroomCommand(request.ClassroomId), ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case JoinLiveClassroomError.Forbidden:
                    await ClassroomProblems.SendForbiddenAsync(HttpContext, ct);
                    return;

                case JoinLiveClassroomError.ParticipantRemoved:
                    await ClassroomProblems.SendParticipantRemovedAsync(HttpContext, ct);
                    return;

                case JoinLiveClassroomError.NotFound:
                    await ClassroomProblems.SendNotFoundAsync(HttpContext, ct);
                    return;

                case JoinLiveClassroomError.ClassroomClosed:
                    await ClassroomProblems.SendClosedAsync(HttpContext, ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected join classroom error: {result.Error}");
            }
        }

        var join = result.Join!;

        await Send.OkAsync(
            new JoinLiveClassroomResponse(
                join.Connection.ServerUrl,
                join.Connection.AccessToken,
                join.Connection.ExpiresAt,
                join.ParticipantId,
                join.DisplayName,
                join.IsModerator,
                join.CanPublishMedia),
            ct);
    }
}
