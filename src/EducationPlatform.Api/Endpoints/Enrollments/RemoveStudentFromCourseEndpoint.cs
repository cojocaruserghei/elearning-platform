using EducationPlatform.Application.Enrollments.UseCases.Commands.RemoveStudentFromCourse;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Enrollments;

public sealed class RemoveStudentFromCourseEndpoint(ISender sender)
    : EndpointWithoutRequest
{
    public override void Configure()
    {
        Delete("/api/courses/{id:guid}/enrollments/{studentId:guid}");
        Policies("TeacherOrAdmin");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(
            new RemoveStudentFromCourseCommand(
                Route<Guid>("id"),
                Route<Guid>("studentId")),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case RemoveStudentFromCourseError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case RemoveStudentFromCourseError.CourseNotFound:
                case RemoveStudentFromCourseError.EnrollmentNotFound:
                    await Send.NotFoundAsync(ct);
                    return;

                case RemoveStudentFromCourseError.AlreadyWithdrawn:
                    await EnrollmentConflicts.SendAsync(
                        HttpContext,
                        "Enrollment already withdrawn.",
                        "The student is no longer enrolled in this course.",
                        ct);
                    return;

                case RemoveStudentFromCourseError.CourseArchived:
                    await EnrollmentConflicts.SendAsync(
                        HttpContext,
                        "Course is archived.",
                        "Students can't be removed from an archived course.",
                        ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected remove student error: {result.Error}");
            }
        }

        await Send.NoContentAsync(ct);
    }
}
