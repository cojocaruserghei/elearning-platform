using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Queries.GetCourseTeacherChanges;

/// <summary>027 FR-015: the course's teacher-change history, newest first.</summary>
public sealed record GetCourseTeacherChangesQuery(Guid CourseId) : IRequest<GetCourseTeacherChangesResult>;
