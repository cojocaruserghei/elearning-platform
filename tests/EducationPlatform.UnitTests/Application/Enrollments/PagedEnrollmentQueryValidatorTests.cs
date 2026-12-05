using EducationPlatform.Application.Enrollments.UseCases.Queries.GetCourseRoster;
using EducationPlatform.Application.Enrollments.UseCases.Queries.GetStudentEnrollments;

namespace EducationPlatform.UnitTests.Application.Enrollments;

public sealed class PagedEnrollmentQueryValidatorTests
{
    [Theory]
    [InlineData(1, 20, true)]
    [InlineData(1, 100, true)]
    [InlineData(0, 20, false)]
    [InlineData(1, 0, false)]
    [InlineData(1, 101, false)]
    public void Roster_ValidatesPaging(int pageNumber, int pageSize, bool expectedValid)
    {
        var result = new GetCourseRosterQueryValidator()
            .Validate(new GetCourseRosterQuery(Guid.NewGuid(), pageNumber, pageSize));

        Assert.Equal(expectedValid, result.IsValid);
    }

    [Fact]
    public void Roster_RequiresCourseId()
    {
        var result = new GetCourseRosterQueryValidator().Validate(new GetCourseRosterQuery(Guid.Empty));

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(1, 20, true)]
    [InlineData(0, 20, false)]
    [InlineData(1, 101, false)]
    public void StudentEnrollments_ValidatesPaging(int pageNumber, int pageSize, bool expectedValid)
    {
        var result = new GetStudentEnrollmentsQueryValidator()
            .Validate(new GetStudentEnrollmentsQuery(Guid.NewGuid(), pageNumber, pageSize));

        Assert.Equal(expectedValid, result.IsValid);
    }

    [Fact]
    public void StudentEnrollments_RequiresStudentId()
    {
        var result = new GetStudentEnrollmentsQueryValidator().Validate(new GetStudentEnrollmentsQuery(Guid.Empty));

        Assert.False(result.IsValid);
    }
}
