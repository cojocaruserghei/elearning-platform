using EducationPlatform.Api.Endpoints.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.UseCases.Queries.GetTeacherStudents;
using EducationPlatform.Application.Profiles.Services;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Enrollments;

/// <summary>018 US4: the teacher's current and former students (contracts/teacher-students-api.md).</summary>
public sealed class GetMyStudentsEndpoint(ISender sender, AvatarUrls avatarUrls)
    : Endpoint<GetMyStudentsRequest, GetMyStudentsResponse>
{
    public override void Configure()
    {
        Get("/api/me/students");
        Policies("TeacherOrAdmin");
    }

    public override async Task HandleAsync(
        GetMyStudentsRequest req,
        CancellationToken ct)
    {
        var status = ParseStatus(req.Status);

        if (ValidationFailed)
        {
            await Send.ErrorsAsync(cancellation: ct);
            return;
        }

        var result = await sender.Send(
            new GetTeacherStudentsQuery(
                req.Search,
                req.CourseId,
                status,
                req.Page,
                req.PageSize),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case GetTeacherStudentsError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected teacher students error: {result.Error}");
            }
        }

        var response = new GetMyStudentsResponse(
            result.Items!
                .Select(student => new TeacherStudentResponse(
                    student.StudentId,
                    student.DisplayName,
                    student.Email,
                    avatarUrls.For(student.AvatarKey),
                    student.IsActive,
                    student.FirstEnrolledAt,
                    student.Courses
                        .Select(course => new TeacherStudentCourseResponse(
                            course.CourseId,
                            course.CourseTitle,
                            course.CourseStatus.ToString(),
                            course.EnrollmentStatus.ToString(),
                            course.EnrolledAt,
                            course.WithdrawnAt,
                            course.WasRemoved))
                        .ToList()))
                .ToList(),
            result.Courses
                .Select(course => new TeacherCourseOptionResponse(
                    course.CourseId,
                    course.Title,
                    course.Status.ToString()))
                .ToList(),
            result.Page,
            result.PageSize,
            result.TotalCount,
            result.TotalPages);

        await Send.OkAsync(response, ct);
    }

    /// <summary>A status name, case ignored. Numbers and unknown names are errors.</summary>
    private TeacherStudentStatusFilter ParseStatus(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return TeacherStudentStatusFilter.All;
        }

        if (Enum.TryParse<TeacherStudentStatusFilter>(value, ignoreCase: true, out var status) &&
            Enum.IsDefined(status) &&
            !value.Trim().All(char.IsAsciiDigit))
        {
            return status;
        }

        AddError(r => r.Status!, $"'{value}' is not a student status.");
        return TeacherStudentStatusFilter.All;
    }
}
