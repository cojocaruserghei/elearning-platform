using EducationPlatform.Application.Courses.Models;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Queries.GetCourses;

/// <param name="Search">Matches the course title or the teacher's display name (020 contracts/courses-list-api.md).</param>
/// <param name="Sort">Newest first by default (020).</param>
/// <param name="InactiveTeacher">Only courses whose teacher is inactive; applied for Admins only (027 FR-017).</param>
public sealed record GetCoursesQuery(
    int PageNumber = 1,
    int PageSize = 10,
    string? Search = null,
    CourseStatus? Status = null,
    Guid? TeacherId = null,
    CourseListSort Sort = CourseListSort.Newest,
    bool InactiveTeacher = false) : IRequest<GetCoursesResult>;
