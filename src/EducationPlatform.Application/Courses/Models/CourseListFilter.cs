using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Courses.Models;

/// <summary>
/// Narrows the courses the caller can already see (016 research R6). Every given value applies (AND).
/// </summary>
/// <param name="Search">
/// Trimmed text, found anywhere in the title or the teacher's display name, ignoring letter case and accents
/// (020 FR-003); null means none.
/// </param>
/// <param name="Status">One course status; null means all.</param>
/// <param name="TeacherId">One teacher's courses; null means all.</param>
/// <param name="Sort">The order of the list (020); newest first by default.</param>
public sealed record CourseListFilter(
    string? Search,
    CourseStatus? Status,
    Guid? TeacherId,
    CourseListSort Sort = CourseListSort.Newest)
{
    public static CourseListFilter None { get; } = new(null, null, null);
}
