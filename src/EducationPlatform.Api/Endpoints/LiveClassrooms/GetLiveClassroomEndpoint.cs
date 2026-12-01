using EducationPlatform.Api.Endpoints.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetLiveClassroom;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.LiveClassrooms;

public sealed class GetLiveClassroomEndpoint(ISender sender)
    : EndpointWithoutRequest<GetLiveClassroomResponse>
{
    public override void Configure()
    {
        Get("/api/classrooms/{ClassroomId:guid}");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var classroomId = Route<Guid>("ClassroomId");

        var result = await sender.Send(
            new GetLiveClassroomQuery(classroomId),
            ct);

        if (!result.IsSuccess)
        {
            switch (result.Error)
            {
                case GetLiveClassroomError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case GetLiveClassroomError.NotFound:
                    await Send.NotFoundAsync(ct);
                    return;

                default:
                    await Send.ErrorsAsync(500, ct);
                    return;
            }
        }

        var classroom = result.Classroom!;
        var session = result.Session!;

        var response = new GetLiveClassroomResponse(
            classroom.Id,
            classroom.CourseSessionId,
            result.CourseTitle!,
            session.Title,
            session.StartsAt,
            session.EndsAt,
            classroom.Status.ToString(),
            session.Status.ToString(),
            classroom.CreatedAt,
            classroom.ClosedAt);

        await Send.OkAsync(response, ct);
    }
}
