using EducationPlatform.Application.Enrollments.DTO;
using MediatR;

namespace EducationPlatform.Application.Enrollments.UseCases.Queries.GetTeacherStudents;

public sealed record GetTeacherStudentsQuery(
    string? Search = null,
    Guid? CourseId = null,
    TeacherStudentStatusFilter Status = TeacherStudentStatusFilter.All,
    int Page = 1,
    int PageSize = 20)
    : IRequest<GetTeacherStudentsResult>;
