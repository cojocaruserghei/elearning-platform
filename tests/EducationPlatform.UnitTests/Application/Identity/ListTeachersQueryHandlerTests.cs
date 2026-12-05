using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Application.Identity.UseCases.Queries.ListTeachers;
using Moq;

namespace EducationPlatform.UnitTests.Application.Identity;

public sealed class ListTeachersQueryHandlerTests
{
    private readonly Mock<IIdentityService> identity = new(MockBehavior.Strict);

    [Fact]
    public async Task Handle_Admin_ListsActiveTeachersWithOnlyIdAndDisplayName()
    {
        var teacher = IdentityTestData.Account(roles: ["Teacher"]) with { DisplayName = "Maria Popescu" };
        UserListFilter? filter = null;
        identity
            .Setup(x => x.ListAsync(It.IsAny<UserListFilter>(), It.IsAny<CancellationToken>()))
            .Callback<UserListFilter, CancellationToken>((value, _) => filter = value)
            .ReturnsAsync(new UserListPage([teacher], 21));

        var result = await Handler("Admin").Handle(
            new ListTeachersQuery("  mar  ", 2, 10),
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(new TeacherOption(teacher.Id, "Maria Popescu"), Assert.Single(result.Items!));
        Assert.Equal(21, result.TotalCount);
        Assert.Equal(2, result.PageNumber);
        Assert.Equal(10, result.PageSize);
        Assert.Equal(3, result.TotalPages);
        Assert.Equal(new UserListFilter("mar", "Teacher", true, 2, 10), filter);
    }

    [Fact]
    public async Task Handle_BlankSearch_SearchesEveryone()
    {
        UserListFilter? filter = null;
        identity
            .Setup(x => x.ListAsync(It.IsAny<UserListFilter>(), It.IsAny<CancellationToken>()))
            .Callback<UserListFilter, CancellationToken>((value, _) => filter = value)
            .ReturnsAsync(new UserListPage([], 0));

        await Handler("Admin").Handle(new ListTeachersQuery("   ", 1, 20), CancellationToken.None);

        Assert.Null(filter!.Search);
    }

    [Theory]
    [InlineData("Teacher")]
    [InlineData("Student")]
    public async Task Handle_NotAdmin_IsForbiddenAndListsNothing(string role)
    {
        var result = await Handler(role).Handle(new ListTeachersQuery(null, 1, 20), CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(ListTeachersError.Forbidden, result.Error);
        identity.VerifyNoOtherCalls();
    }

    private ListTeachersQueryHandler Handler(string role) =>
        new(IdentityTestData.CurrentUser(Guid.NewGuid(), role).Object, identity.Object);
}
