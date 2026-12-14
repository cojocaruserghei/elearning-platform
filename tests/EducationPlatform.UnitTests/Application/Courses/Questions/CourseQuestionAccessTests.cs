using EducationPlatform.Application.Courses.Questions.Services;

namespace EducationPlatform.UnitTests.Application.Courses.Questions;

/// <summary>029 FR-015, FR-016, BR-004 to BR-006, research R3.</summary>
public sealed class CourseQuestionAccessTests
{
    private readonly QuestionTestKit kit = new();

    [Fact]
    public async Task OwningTeacher_IsTheTeacher()
    {
        var access = await ForAsync(kit.TeacherId, "Teacher");

        Assert.Equal(CourseQuestionRole.Teacher, access.Role);
        Assert.Same(kit.Course, access.Course);
        Assert.Equal(kit.TeacherId, access.UserId);
    }

    [Fact]
    public async Task EnrolledStudent_IsAStudent()
    {
        Assert.Equal(CourseQuestionRole.Student, (await ForAsync(kit.StudentId, "Student")).Role);
    }

    [Fact]
    public async Task WithdrawnStudent_HasNoRole_UntilTheyEnrollAgain()
    {
        kit.Withdraw(kit.StudentId);
        Assert.Equal(CourseQuestionRole.None, (await ForAsync(kit.StudentId, "Student")).Role);

        kit.Enroll(kit.StudentId);
        Assert.Equal(CourseQuestionRole.Student, (await ForAsync(kit.StudentId, "Student")).Role);
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("Teacher")]
    [InlineData("Student")]
    public async Task AnyoneElse_HasNoRole(string role)
    {
        Assert.Equal(CourseQuestionRole.None, (await ForAsync(Guid.NewGuid(), role)).Role);
    }

    [Fact]
    public async Task AdminWhoOwnsTheCourse_NeedsTheTeacherRole()
    {
        Assert.Equal(CourseQuestionRole.None, (await ForAsync(kit.TeacherId, "Admin")).Role);
        Assert.Equal(CourseQuestionRole.Teacher, (await ForAsync(kit.TeacherId, "Admin", "Teacher")).Role);
    }

    [Fact]
    public async Task OwnerWhoIsAlsoEnrolled_IsTheTeacher()
    {
        kit.Enroll(kit.TeacherId);

        Assert.Equal(CourseQuestionRole.Teacher, (await ForAsync(kit.TeacherId, "Student", "Teacher")).Role);
    }

    [Fact]
    public async Task NotSignedInOrMissingCourse_HasNoRoleAndNoCourse()
    {
        var signedOut = await ForAsync(null);
        var missing = await kit.AsTeacher().Access.ForAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Equal((CourseQuestionRole.None, null), (signedOut.Role, signedOut.Course));
        Assert.Equal((CourseQuestionRole.None, null), (missing.Role, missing.Course));
    }

    private Task<CourseQuestionAccessResult> ForAsync(Guid? userId, params string[] roles) =>
        kit.As(userId, roles).Access.ForAsync(kit.Course.Id, CancellationToken.None);
}
