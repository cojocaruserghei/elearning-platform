using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Application.Identity.UseCases.Queries.SearchStudents;
using EducationPlatform.UnitTests.Application.CourseInvitations;
using Moq;

namespace EducationPlatform.UnitTests.Application.Identity;

public sealed class SearchStudentsQueryHandlerTests
{
    private readonly Mock<IIdentityService> identity = new();

    [Theory]
    [InlineData("Teacher")]
    [InlineData("Admin")]
    public async Task Handle_TeacherOrAdmin_PassesTrimmedSearchAndPaging(string role)
    {
        var student = new StudentOption(Guid.NewGuid(), "Ana Popescu", null);
        identity
            .Setup(x => x.SearchStudentsAsync("ana", 2, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([student], 11));
        var handler = new SearchStudentsQueryHandler(new TestUser(Guid.NewGuid(), role), identity.Object);

        var result = await handler.Handle(new SearchStudentsQuery("  ana ", 2, 10), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(student, Assert.Single(result.Items!));
        Assert.Equal(11, result.TotalCount);
        Assert.Equal(2, result.TotalPages);
    }

    [Fact]
    public async Task Handle_Student_IsForbidden()
    {
        var handler = new SearchStudentsQueryHandler(new TestUser(Guid.NewGuid(), "Student"), identity.Object);

        var result = await handler.Handle(new SearchStudentsQuery("ana", 1, 20), CancellationToken.None);

        Assert.Equal(SearchStudentsError.Forbidden, result.Error);
        identity.VerifyNoOtherCalls();
    }

    // FR-014: the result type has no email at all.
    [Fact]
    public void StudentOption_HasNoEmail()
    {
        Assert.DoesNotContain(
            typeof(StudentOption).GetProperties(),
            property => property.Name.Contains("Email", StringComparison.OrdinalIgnoreCase));
    }
}
