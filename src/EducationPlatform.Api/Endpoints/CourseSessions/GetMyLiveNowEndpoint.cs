using EducationPlatform.Api.Endpoints.CourseSessions.DTO;
using EducationPlatform.Application.CourseSessions.UseCases.Queries.GetMyLiveNow;
using EducationPlatform.Domain.Entities;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.CourseSessions;

/// <summary>The caller's live sessions and their next seven days, for the Live Now page (018 US1–US3).</summary>
public sealed class GetMyLiveNowEndpoint(
    ISender sender)
    : EndpointWithoutRequest<GetMyLiveNowResponse>
{
    public override void Configure()
    {
        Get("/api/me/live-now");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(new GetMyLiveNowQuery(), ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case GetMyLiveNowError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected live now error: {result.Error}");
            }
        }

        var response = new GetMyLiveNowResponse(
            result.Now,
            result.Live
                .Where(session => session.StartedAt is not null && session.LiveClassroomId is not null)
                .Select(session => new LiveNowLiveItemResponse(
                    session.SessionId,
                    session.CourseId,
                    session.CourseTitle,
                    session.SessionTitle,
                    session.StartsAt,
                    session.EndsAt,
                    session.StartedAt!.Value,
                    session.LiveClassroomId!.Value,
                    session.IsTeaching))
                .ToList(),
            result.Upcoming
                .Select(session => new LiveNowUpcomingItemResponse(
                    session.SessionId,
                    session.CourseId,
                    session.CourseTitle,
                    session.SessionTitle,
                    session.StartsAt,
                    session.EndsAt,
                    session.StartsAt - CourseSession.StartWindowLead,
                    session.IsTeaching))
                .ToList());

        await Send.OkAsync(response, ct);
    }
}
