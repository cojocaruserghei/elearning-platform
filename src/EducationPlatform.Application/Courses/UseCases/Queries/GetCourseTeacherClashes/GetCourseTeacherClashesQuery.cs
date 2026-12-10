using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Queries.GetCourseTeacherClashes;

/// <summary>027 FR-016: the course's upcoming sessions that would clash with <paramref name="TeacherId"/>'s.</summary>
public sealed record GetCourseTeacherClashesQuery(
    Guid CourseId,
    Guid TeacherId) : IRequest<GetCourseTeacherClashesResult>;
