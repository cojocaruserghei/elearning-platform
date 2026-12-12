namespace EducationPlatform.Application.AdminDashboard.Models;

/// <summary>The headline figures (028 data-model.md "DashboardCounts").</summary>
/// <param name="ActiveStudents">Active accounts in the Student role.</param>
/// <param name="EnrolledStudents">Of those, the ones with at least one Active enrollment.</param>
/// <param name="ReadyRecordings">Recordings that can be watched.</param>
/// <param name="RecordedSeconds">Their total duration.</param>
/// <param name="Documents">Course materials, except the ones found infected.</param>
public sealed record DashboardCounts(
    int DraftCourses,
    int PublishedCourses,
    int ArchivedCourses,
    int ActiveStudents,
    int EnrolledStudents,
    int ReadyRecordings,
    long RecordedSeconds,
    int Documents,
    long DocumentBytes)
{
    public int TotalCourses => DraftCourses + PublishedCourses + ArchivedCourses;

    /// <summary>FR-004. The two counts are read one after the other, so this never goes below zero.</summary>
    public int NotEnrolledStudents => Math.Max(0, ActiveStudents - EnrolledStudents);
}
