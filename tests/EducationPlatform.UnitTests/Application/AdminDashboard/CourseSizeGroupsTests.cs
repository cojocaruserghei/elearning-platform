using EducationPlatform.Application.AdminDashboard;
using EducationPlatform.Application.AdminDashboard.Models;

namespace EducationPlatform.UnitTests.Application.AdminDashboard;

/// <summary>028 FR-007: every course is in exactly one of four fixed groups.</summary>
public sealed class CourseSizeGroupsTests
{
    [Theory]
    [InlineData(0, CourseSize.None)]
    [InlineData(1, CourseSize.Small)]
    [InlineData(10, CourseSize.Small)]
    [InlineData(11, CourseSize.Medium)]
    [InlineData(50, CourseSize.Medium)]
    [InlineData(51, CourseSize.Large)]
    [InlineData(5000, CourseSize.Large)]
    public void Assign_PutsACourseInTheGroupOfItsSize(int enrolledStudents, CourseSize expected)
    {
        var groups = CourseSizeGroups.Assign([enrolledStudents]);

        Assert.Equal(expected, Assert.Single(groups, group => group.CourseCount == 1).Key);
        Assert.Equal(1, groups.Sum(group => group.CourseCount));
    }

    [Fact]
    public void Assign_ReturnsEveryGroupInOrder()
    {
        Assert.Equal(
            [
                new CourseSizeGroup(CourseSize.None, 1),
                new CourseSizeGroup(CourseSize.Small, 5),
                new CourseSizeGroup(CourseSize.Medium, 1),
                new CourseSizeGroup(CourseSize.Large, 1)
            ],
            CourseSizeGroups.Assign([60, 12, 9, 9, 5, 3, 1, 0]));
    }

    [Fact]
    public void Assign_WithoutCourses_ReturnsFourEmptyGroups()
    {
        Assert.Equal([0, 0, 0, 0], CourseSizeGroups.Assign([]).Select(group => group.CourseCount));
    }
}
