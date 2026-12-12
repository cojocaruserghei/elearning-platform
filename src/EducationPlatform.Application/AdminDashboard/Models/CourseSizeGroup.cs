namespace EducationPlatform.Application.AdminDashboard.Models;

/// <summary>How many courses have a number of enrolled students within the group's bounds (FR-007).</summary>
public sealed record CourseSizeGroup(CourseSize Key, int CourseCount);
