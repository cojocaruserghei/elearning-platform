using EducationPlatform.Api.Endpoints.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetLiveClassroom;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.LiveClassrooms;

public sealed class GetLiveClassroomEndpoint(ISender sender)
    : Endpoint<ClassroomRequest, GetLiveClassroomResponse>
{
    public override void Configure()
    {
        Get("/api/classrooms/{ClassroomId:guid}");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(ClassroomRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new GetLiveClassroomQuery(request.ClassroomId), ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case GetLiveClassroomError.Forbidden:
                    await ClassroomProblems.SendForbiddenAsync(HttpContext, ct);
                    return;

                case GetLiveClassroomError.NotFound:
                    await ClassroomProblems.SendNotFoundAsync(HttpContext, ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected get classroom error: {result.Error}");
            }
        }

        var classroom = result.Classroom!;
        var session = result.Session!;

        await Send.OkAsync(
            new GetLiveClassroomResponse(
                classroom.Id,
                classroom.CourseSessionId,
                result.CourseTitle!,
                session.Title,
                session.StartsAt,
                session.EndsAt,
                classroom.Status.ToString(),
                session.Status.ToString(),
                classroom.CreatedAt,
                classroom.ClosedAt,
                result.IsRecording,
                session.CourseId,
                result.IsModerator,
                result.IsCourseTeacher),
            ct);
    }
}
