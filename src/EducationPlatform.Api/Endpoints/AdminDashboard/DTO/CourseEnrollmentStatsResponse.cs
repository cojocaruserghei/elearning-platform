using EducationPlatform.Application.AdminDashboard;
using EducationPlatform.Application.AdminDashboard.Models;

namespace EducationPlatform.Api.Endpoints.AdminDashboard.DTO;

/// <summary>The body of <c>GET /api/admin/dashboard/course-enrollments</c> (028 contract).</summary>
public sealed record CourseEnrollmentStatsResponse(
    IReadOnlyList<CourseSizeGroupResponse> SizeGroups,
    IReadOnlyList<TopCourseResponse> TopCourses,
    DateTimeOffset GeneratedAt)
{
    public static CourseEnrollmentStatsResponse From(
        IReadOnlyList<CourseSizeGroup> sizeGroups,
        IReadOnlyList<TopCourseRow> topCourses,
        DateTimeOffset generatedAt) =>
        new(
            sizeGroups.Select(CourseSizeGroupResponse.From).ToArray(),
            topCourses.Select((course, index) => TopCourseResponse.From(index + 1, course)).ToArray(),
            generatedAt);
}

/// <param name="Key"><c>none</c>, <c>small</c>, <c>medium</c> or <c>large</c>.</param>
/// <param name="MaxStudents">Null for the last group, which has no upper bound.</param>
public sealed record CourseSizeGroupResponse(string Key, int MinStudents, int? MaxStudents, int CourseCount)
{
    public static CourseSizeGroupResponse From(CourseSizeGroup group)
    {
        var (min, max) = CourseSizeGroups.Bounds(group.Key);

        return new CourseSizeGroupResponse(group.Key.ToString().ToLowerInvariant(), min, max, group.CourseCount);
    }
}

public sealed record TopCourseResponse(
    int Rank,
    Guid CourseId,
    string Title,
    string Status,
    string TeacherDisplayName,
    int EnrolledStudents)
{
    public static TopCourseResponse From(int rank, TopCourseRow course) =>
        new(
            rank,
            course.CourseId,
            course.Title,
            course.Status.ToString(),
            course.TeacherDisplayName,
            course.EnrolledStudents);
}
