using EducationPlatform.Application.Courses.Services;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.Courses.Materials;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses.Services;

/// <summary>Spec 012 research R8.</summary>
public sealed class CourseContentAccessTests
{
    [Fact]
    public async Task Admin_CanReadAndChange()
    {
        var kit = new ContentTestKit("Admin");

        var read = await kit.Access.ForReadAsync(kit.Course.Id, CancellationToken.None);
        var change = await kit.Access.ForChangeAsync(kit.Course.Id, CancellationToken.None);

        Assert.True(read.IsStaff);
        Assert.True(change.Succeeded);
    }

    [Fact]
    public async Task OwnerTeacher_CanReadAndChange()
    {
        var kit = new ContentTestKit("Teacher");

        var change = await kit.Access.ForChangeAsync(kit.Course.Id, CancellationToken.None);

        Assert.True(change.Succeeded);
        Assert.True(change.IsStaff);
        Assert.Same(kit.Course, change.Course);
    }

    [Fact]
    public async Task ActiveStudent_CanReadButNotChange()
    {
        var kit = new ContentTestKit("Student").Enrolled();

        var read = await kit.Access.ForReadAsync(kit.Course.Id, CancellationToken.None);
        var change = await kit.Access.ForChangeAsync(kit.Course.Id, CancellationToken.None);

        Assert.True(read.Succeeded);
        Assert.False(read.IsStaff);
        Assert.Equal(CourseContentAccessError.Forbidden, change.Error);
    }

    [Fact]
    public async Task WithdrawnStudent_GetsNotFound()
    {
        var kit = new ContentTestKit("Student").Enrolled(EnrollmentStatus.Withdrawn);

        var read = await kit.Access.ForReadAsync(kit.Course.Id, CancellationToken.None);
        var change = await kit.Access.ForChangeAsync(kit.Course.Id, CancellationToken.None);

        Assert.Equal(CourseContentAccessError.NotFound, read.Error);
        Assert.Equal(CourseContentAccessError.NotFound, change.Error);
    }

    [Fact]
    public async Task NotEnrolledStudent_GetsNotFound()
    {
        var kit = new ContentTestKit("Student");

        var read = await kit.Access.ForReadAsync(kit.Course.Id, CancellationToken.None);

        Assert.Equal(CourseContentAccessError.NotFound, read.Error);
    }

    [Fact]
    public async Task OtherTeacher_GetsNotFound()
    {
        var kit = new ContentTestKit("Teacher", owner: false);

        var read = await kit.Access.ForReadAsync(kit.Course.Id, CancellationToken.None);
        var change = await kit.Access.ForChangeAsync(kit.Course.Id, CancellationToken.None);

        Assert.Equal(CourseContentAccessError.NotFound, read.Error);
        Assert.Equal(CourseContentAccessError.NotFound, change.Error);
    }

    [Fact]
    public async Task MissingCourse_GetsNotFound()
    {
        var kit = new ContentTestKit("Admin");

        var read = await kit.Access.ForReadAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Equal(CourseContentAccessError.NotFound, read.Error);
    }

    [Fact]
    public async Task Anonymous_GetsNotFound()
    {
        var kit = new ContentTestKit("Admin");
        kit.CurrentUser.SetupGet(x => x.IsAuthenticated).Returns(false);

        var read = await kit.Access.ForReadAsync(kit.Course.Id, CancellationToken.None);

        Assert.Equal(CourseContentAccessError.NotFound, read.Error);
    }

    [Fact]
    public async Task ArchivedCourse_IsReadableButNotChangeable()
    {
        var kit = new ContentTestKit("Teacher", archived: true);

        var read = await kit.Access.ForReadAsync(kit.Course.Id, CancellationToken.None);
        var change = await kit.Access.ForChangeAsync(kit.Course.Id, CancellationToken.None);

        Assert.True(read.Succeeded);
        Assert.Equal(CourseContentAccessError.CourseArchived, change.Error);
    }

    [Fact]
    public async Task ArchivedCourse_StudentStillGetsForbiddenOnChange()
    {
        var kit = new ContentTestKit("Student", archived: true).Enrolled();

        var change = await kit.Access.ForChangeAsync(kit.Course.Id, CancellationToken.None);

        Assert.Equal(CourseContentAccessError.Forbidden, change.Error);
    }
}
