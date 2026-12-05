using EducationPlatform.Api.Endpoints.Users.DTO;
using EducationPlatform.Application.Identity.UseCases.Queries.ListTeachers;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Users;

/// <summary>Active teachers for the Admin's teacher picker when creating a course (007 FR-010).</summary>
public sealed class ListTeachersEndpoint(ISender sender) : Endpoint<ListTeachersRequest>
{
    public override void Configure()
    {
        // A literal segment, so it never matches /api/users/{id:guid}.
        Get("/api/users/teachers");
        Policies("AdminOnly");
    }

    public override async Task HandleAsync(ListTeachersRequest req, CancellationToken ct)
    {
        var result = await sender.Send(
            new ListTeachersQuery(req.Search, req.Page, req.PageSize),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case ListTeachersError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException($"Unexpected list teachers error: {result.Error}");
            }
        }

        await Send.OkAsync(
            new TeacherListResponse(
                result.Items!.Select(TeacherOptionResponse.From).ToArray(),
                result.TotalCount,
                result.PageNumber,
                result.PageSize,
                result.TotalPages),
            ct);
    }
}
