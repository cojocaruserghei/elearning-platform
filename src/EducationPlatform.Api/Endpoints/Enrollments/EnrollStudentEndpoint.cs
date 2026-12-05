using EducationPlatform.Api.Endpoints.CourseInvitations;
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

        // The body is optional (002 enrolls with none; 008 may send a token). Without this, routing
        // answers 415 to a request with no JSON content type, before the binder runs.
        Description(builder => builder.ClearDefaultAccepts());
        RequestBinder(new EnrollStudentRequestBinder());
    }

    public override async Task HandleAsync(
        EnrollStudentRequest request,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new EnrollStudentCommand(
                request.Id,
                string.IsNullOrEmpty(request.InvitationToken) ? null : request.InvitationToken),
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

                case EnrollStudentError.RemovedByStaff:
                    HttpContext.Response.StatusCode = StatusCodes.Status409Conflict;

                    await HttpContext.Response.WriteAsJsonAsync(
                        new ProblemDetails
                        {
                            Status = StatusCodes.Status409Conflict,
                            Title = "You were removed from this course.",
                            Detail = "Ask the course's teacher or an administrator to let you enroll again."
                        },
                        ct);
                    return;

                case EnrollStudentError.InvitationNotValid:
                    await InvitationConflicts.SendConflictAsync(HttpContext, InvitationConflicts.NotValid, ct);
                    return;

                case EnrollStudentError.InvitationForAnotherUser:
                    await InvitationConflicts.SendForbiddenAsync(HttpContext, InvitationConflicts.OtherEmail, ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected enrollment error: {result.Error}");
            }
        }

        var enrollment = result.Enrollment!;

        // Set by hand: Send.CreatedAtAsync needs LinkGenerator, and the URL is a fixed shape.
        HttpContext.Response.Headers.Location =
            GetMyCourseEnrollmentEndpoint.PathFor(enrollment.CourseId);

        await Send.ResponseAsync(
            EnrollmentResponse.From(enrollment),
            StatusCodes.Status201Created,
            ct);
    }
}
