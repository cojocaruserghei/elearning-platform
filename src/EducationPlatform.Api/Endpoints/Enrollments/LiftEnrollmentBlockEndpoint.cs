using EducationPlatform.Application.Enrollments.UseCases.Commands.LiftEnrollmentBlock;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Enrollments;

public sealed class LiftEnrollmentBlockEndpoint(ISender sender)
    : EndpointWithoutRequest
{
    public override void Configure()
    {
        Post("/api/courses/{id:guid}/enrollments/{studentId:guid}/unblock");
        Policies("TeacherOrAdmin");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(
            new LiftEnrollmentBlockCommand(
                Route<Guid>("id"),
                Route<Guid>("studentId")),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case LiftEnrollmentBlockError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case LiftEnrollmentBlockError.CourseNotFound:
                case LiftEnrollmentBlockError.EnrollmentNotFound:
                    await Send.NotFoundAsync(ct);
                    return;

                case LiftEnrollmentBlockError.NotBlocked:
                    await EnrollmentConflicts.SendAsync(
                        HttpContext,
                        "Student is not blocked.",
                        "Only a student removed by staff can be unblocked.",
                        ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected lift block error: {result.Error}");
            }
        }

        await Send.NoContentAsync(ct);
    }
}
