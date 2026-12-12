using EducationPlatform.Application.AdminDashboard.Models;

namespace EducationPlatform.Application.AdminDashboard;

/// <summary>The size groups of "Courses by enrolled students" (FR-007): 0, 1 to 10, 11 to 50 and 51 or more.</summary>
public static class CourseSizeGroups
{
    private static readonly CourseSize[] Keys =
        [CourseSize.None, CourseSize.Small, CourseSize.Medium, CourseSize.Large];

    /// <summary>The smallest and largest number of students in a group; no largest for the last one.</summary>
    public static (int Min, int? Max) Bounds(CourseSize key) => key switch
    {
        CourseSize.None => (0, 0),
        CourseSize.Small => (1, 10),
        CourseSize.Medium => (11, 50),
        CourseSize.Large => (51, null),
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Unknown course size.")
    };

    /// <summary>All four groups in order, also the ones without courses.</summary>
    public static IReadOnlyList<CourseSizeGroup> Assign(IEnumerable<int> enrolledStudentsPerCourse)
    {
        var courses = enrolledStudentsPerCourse.CountBy(KeyFor).ToDictionary();

        return Keys
            .Select(key => new CourseSizeGroup(key, courses.GetValueOrDefault(key)))
            .ToArray();
    }

    private static CourseSize KeyFor(int enrolledStudents) =>
        Keys.First(key => Bounds(key).Max is not { } max || enrolledStudents <= max);
}
