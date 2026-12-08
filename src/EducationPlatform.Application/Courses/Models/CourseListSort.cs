namespace EducationPlatform.Application.Courses.Models;

/// <summary>The order of the Courses list (020 data-model.md). Every order ends with the course Id.</summary>
public enum CourseListSort
{
    /// <summary>Created most recently first (the default).</summary>
    Newest = 1,

    /// <summary>Created longest ago first.</summary>
    Oldest = 2
}
