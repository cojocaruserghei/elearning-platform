using EducationPlatform.Application.Enrollments.UseCases.Commands.WithdrawEnrollment;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.Api.Endpoints.Enrollments;

public sealed class WithdrawEnrollmentEndpoint(ISender sender)
    : EndpointWithoutRequest
{
    public override void Configure()
    {
        Delete("/api/courses/{id:guid}/enrollments");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var courseId = Route<Guid>("id");

        var result = await sender.Send(
            new WithdrawEnrollmentCommand(courseId),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case WithdrawEnrollmentError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case WithdrawEnrollmentError.NotFound:
                    await Send.NotFoundAsync(ct);
                    return;

                case WithdrawEnrollmentError.AlreadyWithdrawn:
                    HttpContext.Response.StatusCode = StatusCodes.Status409Conflict;

                    await HttpContext.Response.WriteAsJsonAsync(
                        new ProblemDetails
                        {
                            Status = StatusCodes.Status409Conflict,
                            Title = "Enrollment already withdrawn.",
                            Detail = "You have already withdrawn from this course."
                        },
                        ct);
                    return;

                case WithdrawEnrollmentError.CourseArchived:
                    HttpContext.Response.StatusCode = StatusCodes.Status409Conflict;

                    await HttpContext.Response.WriteAsJsonAsync(
                        new ProblemDetails
                        {
                            Status = StatusCodes.Status409Conflict,
                            Title = "Course is archived.",
                            Detail = "You can't withdraw from a course that has been archived."
                        },
                        ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected withdrawal error: {result.Error}");
            }
        }

        await Send.NoContentAsync(ct);
    }
}
