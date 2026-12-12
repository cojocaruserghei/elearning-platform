using EducationPlatform.Application.AdminDashboard.Models;

namespace EducationPlatform.Application.AdminDashboard.Interfaces;

/// <summary>
/// Read-only, platform-wide figures for the Admin dashboard (028). Every call counts existing data; nothing
/// is loaded as an entity, cached or written (research R1, R2).
/// </summary>
public interface IAdminDashboardReadRepository
{
    Task<DashboardCounts> GetCountsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// The number of Active enrollments of every Published or Archived course, 0 included, in no
    /// particular order (FR-007).
    /// </summary>
    Task<IReadOnlyList<int>> GetActiveEnrollmentCountsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// The Published or Archived courses with the most Active enrollments, then by title and ID. Courses
    /// without any are left out (FR-008).
    /// </summary>
    Task<IReadOnlyList<TopCourseRow>> GetTopCoursesAsync(int count, CancellationToken cancellationToken = default);

    /// <summary>
    /// Enrollments and student registrations in each period. A period runs from its start to the next one;
    /// the last is open-ended. <paramref name="periodStarts"/> must be in ascending order.
    /// </summary>
    Task<TrendCounts> GetTrendCountsAsync(
        IReadOnlyList<DateTimeOffset> periodStarts,
        CancellationToken cancellationToken = default);
}
