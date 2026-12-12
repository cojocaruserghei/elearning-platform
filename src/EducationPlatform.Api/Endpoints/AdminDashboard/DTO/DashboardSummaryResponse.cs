using EducationPlatform.Application.AdminDashboard.Models;

namespace EducationPlatform.Api.Endpoints.AdminDashboard.DTO;

/// <summary>The body of <c>GET /api/admin/dashboard/summary</c> (028 contract).</summary>
public sealed record DashboardSummaryResponse(
    DashboardCoursesResponse Courses,
    DashboardStudentsResponse Students,
    DashboardRecordingsResponse Recordings,
    DashboardDocumentsResponse Documents,
    DateTimeOffset GeneratedAt)
{
    public static DashboardSummaryResponse From(DashboardCounts counts, DateTimeOffset generatedAt) =>
        new(
            new DashboardCoursesResponse(
                counts.DraftCourses,
                counts.PublishedCourses,
                counts.ArchivedCourses,
                counts.TotalCourses),
            new DashboardStudentsResponse(
                counts.EnrolledStudents,
                counts.NotEnrolledStudents,
                counts.ActiveStudents),
            new DashboardRecordingsResponse(counts.ReadyRecordings, counts.RecordedSeconds),
            new DashboardDocumentsResponse(counts.Documents, counts.DocumentBytes),
            generatedAt);
}

public sealed record DashboardCoursesResponse(int Draft, int Published, int Archived, int Total);

public sealed record DashboardStudentsResponse(int Enrolled, int NotEnrolled, int Total);

public sealed record DashboardRecordingsResponse(int Count, long TotalSeconds);

public sealed record DashboardDocumentsResponse(int Count, long TotalBytes);
