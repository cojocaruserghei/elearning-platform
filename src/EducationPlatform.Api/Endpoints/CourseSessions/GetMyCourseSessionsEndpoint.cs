using EducationPlatform.Api.Endpoints.CourseSessions.DTO;
using EducationPlatform.Application.CourseSessions.UseCases.Queries.GetMyCourseSessions;
using EducationPlatform.Domain.Enums;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.CourseSessions;

public sealed class GetMyCourseSessionsEndpoint(
    ISender sender)
    : Endpoint<GetMyCourseSessionsRequest, GetMyCourseSessionsResponse>
{
    public override void Configure()
    {
        Get("/api/me/course-sessions");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(
        GetMyCourseSessionsRequest req,
        CancellationToken ct)
    {
        var statuses = ParseStatuses(req.Status);

        if (ValidationFailed)
        {
            await Send.ErrorsAsync(cancellation: ct);
            return;
        }

        var result = await sender.Send(
            new GetMyCourseSessionsQuery(req.From, req.To, statuses),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case GetMyCourseSessionsError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected my course sessions error: {result.Error}");
            }
        }

        var response = new GetMyCourseSessionsResponse(
            result.Sessions
                .Select(mine => new MyCourseSessionItemResponse(
                    mine.Item.Session.Id,
                    mine.Item.Session.CourseId,
                    mine.Item.CourseTitle,
                    mine.Item.TeacherDisplayName,
                    mine.Item.Session.Title,
                    mine.Item.Session.Description,
                    mine.Item.Session.StartsAt,
                    mine.Item.Session.EndsAt,
                    mine.Item.Session.Status.ToString(),
                    mine.Item.LiveClassroomId,
                    mine.IsTeaching))
                .ToList());

        await Send.OkAsync(response, ct);
    }

    /// <summary>
    /// Status names, case ignored. Numbers and unknown names are errors (010 contracts/my-course-sessions-api.md).
    /// </summary>
    private List<CourseSessionStatus>? ParseStatuses(List<string>? values)
    {
        if (values is null || values.Count == 0)
        {
            return null;
        }

        var statuses = new List<CourseSessionStatus>(values.Count);

        foreach (var value in values)
        {
            if (Enum.TryParse<CourseSessionStatus>(value, ignoreCase: true, out var status) &&
                Enum.IsDefined(status) &&
                !value.Trim().All(char.IsAsciiDigit))
            {
                statuses.Add(status);
            }
            else
            {
                AddError(r => r.Status!, $"'{value}' is not a session status.");
            }
        }

        return statuses;
    }
}
