using EducationPlatform.Application.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.UseCases.Queries.GetTeacherStudents;

namespace EducationPlatform.UnitTests.Application.Enrollments;

/// <summary>018 data-model.md <c>TeacherStudentFilter</c>.</summary>
public sealed class GetTeacherStudentsQueryValidatorTests
{
    private readonly GetTeacherStudentsQueryValidator validator = new();

    [Theory]
    [InlineData(null, true)]
    [InlineData("ana", true)]
    [InlineData(100, true)]
    [InlineData(101, false)]
    public void Search_AtMost100Characters(object? search, bool expectedValid)
    {
        var text = search is int length ? new string('a', length) : (string?)search;

        var result = validator.Validate(new GetTeacherStudentsQuery(Search: text));

        Assert.Equal(expectedValid, result.IsValid);
    }

    [Fact]
    public void Search_IsMeasuredAfterTrimming()
    {
        var result = validator.Validate(new GetTeacherStudentsQuery(Search: "  " + new string('a', 100) + "  "));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(TeacherStudentStatusFilter.All, true)]
    [InlineData(TeacherStudentStatusFilter.Enrolled, true)]
    [InlineData(TeacherStudentStatusFilter.Left, true)]
    [InlineData((TeacherStudentStatusFilter)7, false)]
    public void Status_MustBeKnown(TeacherStudentStatusFilter status, bool expectedValid)
    {
        var result = validator.Validate(new GetTeacherStudentsQuery(Status: status));

        Assert.Equal(expectedValid, result.IsValid);
    }

    [Theory]
    [InlineData(1, 1, true)]
    [InlineData(1, 20, true)]
    [InlineData(3, 50, true)]
    [InlineData(0, 20, false)]
    [InlineData(1, 0, false)]
    [InlineData(1, 51, false)]
    public void Paging_IsBounded(int page, int pageSize, bool expectedValid)
    {
        var result = validator.Validate(new GetTeacherStudentsQuery(Page: page, PageSize: pageSize));

        Assert.Equal(expectedValid, result.IsValid);
    }
}
