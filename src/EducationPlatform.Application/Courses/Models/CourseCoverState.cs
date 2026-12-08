using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Courses.Models;

/// <summary>What the public cover route needs to know about a course (019 research R5).</summary>
public sealed record CourseCoverState(CourseStatus Status, Guid? CoverId);
