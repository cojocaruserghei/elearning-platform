using EducationPlatform.Api.Endpoints.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.UseCases.Commands.EnrollStudent;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.Api.Endpoints.Enrollments;

public sealed class EnrollStudentEndpoint(ISender sender)
    : Endpoint<EnrollStudentRequest, EnrollmentResponse>
{
    public override void Configure()
    {
        Post("/api/courses/{id:guid}/enrollments");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(
        EnrollStudentRequest request,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new EnrollStudentCommand(request.Id),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case EnrollStudentError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case EnrollStudentError.CourseNotFound:
                    await Send.NotFoundAsync(ct);
                    return;

                case EnrollStudentError.CourseNotAvailable:
                    HttpContext.Response.StatusCode = StatusCodes.Status409Conflict;

                    await HttpContext.Response.WriteAsJsonAsync(
                        new ProblemDetails
                        {
                            Status = StatusCodes.Status409Conflict,
                            Title = "Course is not available for enrollment.",
                            Detail = "Only published courses can be enrolled in."
                        },
                        ct);
                    return;

                case EnrollStudentError.AlreadyEnrolled:
                    HttpContext.Response.StatusCode = StatusCodes.Status409Conflict;

                    await HttpContext.Response.WriteAsJsonAsync(
                        new ProblemDetails
                        {
                            Status = StatusCodes.Status409Conflict,
                            Title = "Already enrolled.",
                            Detail = "You are already enrolled in this course."
                        },
                        ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected enrollment error: {result.Error}");
            }
        }

        var enrollment = result.Enrollment!;

        var response = new EnrollmentResponse(
            enrollment.Id,
            enrollment.CourseId,
            enrollment.StudentId,
            enrollment.Status.ToString(),
            enrollment.EnrolledAt);

        HttpContext.Response.StatusCode = StatusCodes.Status201Created;

        await HttpContext.Response.WriteAsJsonAsync(response, ct);
    }
}
