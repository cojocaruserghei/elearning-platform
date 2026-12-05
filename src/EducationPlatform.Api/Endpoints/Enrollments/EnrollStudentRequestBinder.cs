using System.Text.Json;
using EducationPlatform.Api.Endpoints.Enrollments.DTO;
using FastEndpoints;
using FluentValidation.Results;

namespace EducationPlatform.Api.Endpoints.Enrollments;

/// <summary>
/// Binds the enroll request so a request with no body keeps working (002), as FastEndpoints' default
/// binder answers 415 when a DTO with body properties gets no JSON content. The optional body carries
/// spec 008's invitation token.
/// </summary>
public sealed class EnrollStudentRequestBinder : IRequestBinder<EnrollStudentRequest>
{
    private static readonly JsonSerializerOptions BodyOptions = new(JsonSerializerDefaults.Web);

    public async ValueTask<EnrollStudentRequest> BindAsync(BinderContext ctx, CancellationToken ct)
    {
        var httpRequest = ctx.HttpContext.Request;
        var request = new EnrollStudentRequest();

        if (httpRequest.HasJsonContentType() && httpRequest.ContentLength != 0)
        {
            try
            {
                var body = await httpRequest.ReadFromJsonAsync<EnrollStudentRequest>(BodyOptions, ct);
                request.InvitationToken = body?.InvitationToken;
            }
            catch (JsonException)
            {
                ctx.ValidationFailures.Add(new ValidationFailure("body", "The request body isn't valid JSON."));
            }
        }

        // The route constraint {id:guid} guarantees the value parses.
        request.Id = Guid.Parse((string)httpRequest.RouteValues["id"]!);

        return request;
    }
}
