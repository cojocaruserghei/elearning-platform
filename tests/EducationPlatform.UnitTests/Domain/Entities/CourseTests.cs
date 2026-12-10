using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.UnitTests.Domain.Entities;

public class CourseTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private static Course CreateCourse()
    {
        return Course.Create(
            "C# Fundamentals",
            "Introduction to C#",
            Guid.NewGuid(),
            Now);
    }

    [Fact]
    public void Create_ShouldInitializeEmptySessionsCollection()
    {
        var course = CreateCourse();

        Assert.NotNull(course.Sessions);
        Assert.Empty(course.Sessions);
    }

    [Fact]
    public void Sessions_ShouldNotAllowExternalModification()
    {
        var course = CreateCourse();

        var session = CourseSession.Create(
            course.Id,
            "Introduction to C#",
            null,
            Now.AddDays(1),
            Now.AddDays(1).AddHours(1),
            Now);

        var sessions = Assert.IsAssignableFrom<ICollection<CourseSession>>(
            course.Sessions);

        Assert.Throws<NotSupportedException>(() => sessions.Add(session));
    }

    [Fact]
    public void Create_ShouldInitializeCourseAsDraft()
    {
        var teacherId = Guid.NewGuid();

        var course = Course.Create(
            "C# Fundamentals",
            "Introduction to C#",
            teacherId,
            Now);

        Assert.NotEqual(Guid.Empty, course.Id);
        Assert.Equal("C# Fundamentals", course.Title);
        Assert.Equal("Introduction to C#", course.Description);
        Assert.Equal(teacherId, course.TeacherId);
        Assert.Equal(CourseStatus.Draft, course.Status);
        Assert.Equal(Now, course.CreatedAt);
        Assert.Equal(Now, course.UpdatedAt);
    }

    [Fact]
    public void Create_ShouldTrimTitleAndDescription()
    {
        var course = Course.Create(
            "  C# Fundamentals  ",
            "  Introduction to C#  ",
            Guid.NewGuid(),
            Now);

        Assert.Equal("C# Fundamentals", course.Title);
        Assert.Equal("Introduction to C#", course.Description);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void Create_ShouldRejectEmptyTitle(string title)
    {
        Assert.Throws<ArgumentException>(() =>
            Course.Create(title, null, Guid.NewGuid(), Now));
    }

    [Fact]
    public void Create_ShouldRejectEmptyTeacherId()
    {
        Assert.Throws<ArgumentException>(() =>
            Course.Create("C# Fundamentals", null, Guid.Empty, Now));
    }

    [Fact]
    public void UpdateDetails_ShouldUpdateCourseInformation()
    {
        var course = CreateCourse();
        var updatedAt = Now.AddHours(1);

        course.UpdateDetails(
            "Advanced C#",
            "Advanced programming concepts",
            updatedAt);

        Assert.Equal("Advanced C#", course.Title);
        Assert.Equal("Advanced programming concepts", course.Description);
        Assert.Equal(updatedAt, course.UpdatedAt);
        Assert.Equal(CourseStatus.Draft, course.Status);
    }

    [Fact]
    public void Publish_ShouldChangeStatusToPublished()
    {
        var course = CreateCourse();
        var updatedAt = Now.AddHours(1);

        course.Publish(updatedAt);

        Assert.Equal(CourseStatus.Published, course.Status);
        Assert.Equal(updatedAt, course.UpdatedAt);
    }

    [Fact]
    public void Publish_ShouldRejectAlreadyPublishedCourse()
    {
        var course = CreateCourse();
        course.Publish(Now);

        Assert.Throws<InvalidOperationException>(() =>
            course.Publish(Now.AddHours(1)));
    }

    [Fact]
    public void Unpublish_ShouldReturnCourseToDraft()
    {
        var course = CreateCourse();
        course.Publish(Now);

        var updatedAt = Now.AddHours(1);
        course.Unpublish(updatedAt);

        Assert.Equal(CourseStatus.Draft, course.Status);
        Assert.Equal(updatedAt, course.UpdatedAt);
    }

    [Fact]
    public void Unpublish_ShouldRejectDraftCourse()
    {
        var course = CreateCourse();

        Assert.Throws<InvalidOperationException>(() =>
            course.Unpublish(Now));
    }

    [Fact]
    public void Archive_ShouldChangeStatusToArchived()
    {
        var course = CreateCourse();
        var updatedAt = Now.AddHours(1);

        course.Archive(updatedAt);

        Assert.Equal(CourseStatus.Archived, course.Status);
        Assert.Equal(updatedAt, course.UpdatedAt);
    }

    [Fact]
    public void Archive_ShouldRejectAlreadyArchivedCourse()
    {
        var course = CreateCourse();
        course.Archive(Now);

        Assert.Throws<InvalidOperationException>(() =>
            course.Archive(Now.AddHours(1)));
    }

    [Fact]
    public void ArchivedCourse_ShouldRejectDetailsUpdate()
    {
        var course = CreateCourse();
        course.Archive(Now);

        Assert.Throws<InvalidOperationException>(() =>
            course.UpdateDetails("New title", null, Now.AddHours(1)));
    }

    [Fact]
    public void ArchivedCourse_ShouldRejectPublishing()
    {
        var course = CreateCourse();
        course.Archive(Now);

        Assert.Throws<InvalidOperationException>(() =>
            course.Publish(Now.AddHours(1)));
    }

    [Fact]
    public void ArchivedCourse_ShouldRejectUnpublishing()
    {
        var course = CreateCourse();
        course.Archive(Now);

        Assert.Throws<InvalidOperationException>(() =>
            course.Unpublish(Now.AddHours(1)));
    }

    [Fact]
    public void Restore_ShouldReturnArchivedCourseToDraft()
    {
        var course = CreateCourse();
        course.Publish(Now.AddHours(1));
        course.Archive(Now.AddHours(2));

        course.Restore(Now.AddHours(3));

        Assert.Equal(CourseStatus.Draft, course.Status);
        Assert.Equal(Now.AddHours(3), course.UpdatedAt);
    }

    [Fact]
    public void Restore_ShouldRejectDraftCourse()
    {
        var course = CreateCourse();

        Assert.Throws<InvalidOperationException>(() =>
            course.Restore(Now.AddHours(1)));
    }

    [Fact]
    public void Restore_ShouldRejectPublishedCourse()
    {
        var course = CreateCourse();
        course.Publish(Now.AddHours(1));

        Assert.Throws<InvalidOperationException>(() =>
            course.Restore(Now.AddHours(2)));
    }

    [Fact]
    public void EnsureCanBeDeleted_ShouldAllowDraftCourse()
    {
        var course = CreateCourse();

        var exception = Record.Exception(course.EnsureCanBeDeleted);

        Assert.Null(exception);
    }

    [Fact]
    public void EnsureCanBeDeleted_ShouldRejectPublishedCourse()
    {
        var course = CreateCourse();
        course.Publish(Now.AddHours(1));

        Assert.Throws<InvalidOperationException>(course.EnsureCanBeDeleted);
    }

    [Fact]
    public void EnsureCanBeDeleted_ShouldRejectArchivedCourse()
    {
        var course = CreateCourse();
        course.Archive(Now.AddHours(1));

        Assert.Throws<InvalidOperationException>(course.EnsureCanBeDeleted);
    }

    [Theory]
    [InlineData(CourseStatus.Draft)]
    [InlineData(CourseStatus.Published)]
    public void ReassignTeacher_ShouldChangeTeacherAndUpdatedAt(CourseStatus status)
    {
        var course = CreateCourse();

        if (status == CourseStatus.Published)
        {
            course.Publish(Now.AddHours(1));
        }

        var newTeacherId = Guid.NewGuid();

        course.ReassignTeacher(newTeacherId, Now.AddHours(2));

        Assert.Equal(newTeacherId, course.TeacherId);
        Assert.Equal(Now.AddHours(2), course.UpdatedAt);
        Assert.Equal(status, course.Status);
    }

    [Fact]
    public void ReassignTeacher_ShouldRejectTheSameTeacher()
    {
        var course = CreateCourse();
        var updatedAt = course.UpdatedAt;

        Assert.Throws<InvalidOperationException>(() =>
            course.ReassignTeacher(course.TeacherId, Now.AddHours(2)));

        Assert.Equal(updatedAt, course.UpdatedAt);
    }

    [Fact]
    public void ReassignTeacher_ShouldRejectArchivedCourse()
    {
        var course = CreateCourse();
        var teacherId = course.TeacherId;
        course.Archive(Now.AddHours(1));

        Assert.Throws<InvalidOperationException>(() =>
            course.ReassignTeacher(Guid.NewGuid(), Now.AddHours(2)));

        Assert.Equal(teacherId, course.TeacherId);
    }

    [Fact]
    public void ReassignTeacher_ShouldRejectEmptyTeacherId()
    {
        var course = CreateCourse();

        Assert.Throws<ArgumentException>(() =>
            course.ReassignTeacher(Guid.Empty, Now.AddHours(1)));
    }
}
