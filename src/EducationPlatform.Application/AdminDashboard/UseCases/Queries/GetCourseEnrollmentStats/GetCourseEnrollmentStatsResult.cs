using EducationPlatform.Application.AdminDashboard.Models;

namespace EducationPlatform.Application.AdminDashboard.UseCases.Queries.GetCourseEnrollmentStats;

/// <param name="TopCourses">In rank order, the first one being number 1.</param>
public sealed record GetCourseEnrollmentStatsResult(
    bool Succeeded,
    IReadOnlyList<CourseSizeGroup>? SizeGroups,
    IReadOnlyList<TopCourseRow>? TopCourses,
    DateTimeOffset GeneratedAt,
    GetCourseEnrollmentStatsError? Error)
{
    public static GetCourseEnrollmentStatsResult Success(
        IReadOnlyList<CourseSizeGroup> sizeGroups,
        IReadOnlyList<TopCourseRow> topCourses,
        DateTimeOffset generatedAt) =>
        new(true, sizeGroups, topCourses, generatedAt, null);

    public static GetCourseEnrollmentStatsResult Failure(GetCourseEnrollmentStatsError error) =>
        new(false, null, null, default, error);
}
