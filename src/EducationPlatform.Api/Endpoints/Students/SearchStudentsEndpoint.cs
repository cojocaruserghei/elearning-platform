using EducationPlatform.Api.Endpoints.Students.DTO;
using EducationPlatform.Application.Identity.UseCases.Queries.SearchStudents;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Students;

/// <summary>Active Students for the teacher's invite picker (008 FR-014, research R9).</summary>
public sealed class SearchStudentsEndpoint(ISender sender) : Endpoint<SearchStudentsRequest, StudentListResponse>
{
    public override void Configure()
    {
        Get("/api/students");
        Policies("TeacherOrAdmin");
    }

    public override async Task HandleAsync(SearchStudentsRequest req, CancellationToken ct)
    {
        var result = await sender.Send(
            new SearchStudentsQuery(req.Search, req.Page, req.PageSize),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case SearchStudentsError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException($"Unexpected student search error: {result.Error}");
            }
        }

        await Send.OkAsync(
            new StudentListResponse(
                result.Items!.Select(StudentOptionResponse.From).ToArray(),
                result.TotalCount,
                result.PageNumber,
                result.PageSize,
                result.TotalPages),
            ct);
    }
}
