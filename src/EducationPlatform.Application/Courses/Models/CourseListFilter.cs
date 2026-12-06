using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Courses.Models;

/// <summary>
/// Narrows the courses the caller can already see (016 research R6). Every given value applies (AND).
/// </summary>
/// <param name="Search">Trimmed title text, matched case-insensitively anywhere in the title; null means none.</param>
/// <param name="Status">One course status; null means all.</param>
/// <param name="TeacherId">One teacher's courses; null means all.</param>
public sealed record CourseListFilter(
    string? Search,
    CourseStatus? Status,
    Guid? TeacherId)
{
    public static CourseListFilter None { get; } = new(null, null, null);
}
