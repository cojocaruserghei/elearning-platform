using EducationPlatform.Domain.Entities;

namespace EducationPlatform.UnitTests.Domain.Entities;

public sealed class CourseTeacherChangeTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_KeepsEveryValue()
    {
        var courseId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var previousId = Guid.NewGuid();
        var newId = Guid.NewGuid();

        var change = CourseTeacherChange.Create(courseId, adminId, previousId, newId, Now);

        Assert.NotEqual(Guid.Empty, change.Id);
        Assert.Equal(courseId, change.CourseId);
        Assert.Equal(adminId, change.ChangedByUserId);
        Assert.Equal(previousId, change.PreviousTeacherId);
        Assert.Equal(newId, change.NewTeacherId);
        Assert.Equal(Now, change.ChangedAt);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Create_RejectsAnEmptyId(int emptyIndex)
    {
        var ids = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };
        ids[emptyIndex] = Guid.Empty;

        Assert.Throws<ArgumentException>(() =>
            CourseTeacherChange.Create(ids[0], ids[1], ids[2], ids[3], Now));
    }

    [Fact]
    public void Create_RejectsTheSameTeacher()
    {
        var teacherId = Guid.NewGuid();

        Assert.Throws<ArgumentException>(() =>
            CourseTeacherChange.Create(Guid.NewGuid(), Guid.NewGuid(), teacherId, teacherId, Now));
    }
}
