using EducationPlatform.Application.Identity.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPlatform.IntegrationTests.Identity;

/// <summary>Spec 008 T024 (FR-014, research R9): the invite picker's student search on PostgreSQL.</summary>
[Collection(PostgresCollection.Name)]
public sealed class SearchStudentsTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Search_MatchesNameSubstringIgnoringCase_OrTheFullEmail()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var ana = await host.CreateUserAsync("ana.p@example.com", "Student", displayName: "Ana Popescu");
        await host.CreateUserAsync("ion@example.com", "Student", displayName: "Ion Rusu");

        var byName = await SearchAsync(host, "POPES");
        var byEmail = await SearchAsync(host, "Ana.P@Example.com");
        var partialEmail = await SearchAsync(host, "ana.p@exa");

        Assert.Equal(ana, Assert.Single(byName.Items).Id);
        Assert.Equal(ana, Assert.Single(byEmail.Items).Id);
        Assert.Empty(partialEmail.Items);
    }

    [Fact]
    public async Task Search_ListsOnlyActiveStudents()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var student = await host.CreateUserAsync("s@example.com", "Student", displayName: "Maria Student");
        await host.CreateUserAsync("t@example.com", "Teacher", displayName: "Maria Teacher");
        await host.CreateUserAsync("a@example.com", "Admin", displayName: "Maria Admin");
        await host.CreateUserAsync("f@example.com", "Student", isActive: false, displayName: "Maria Former");
        await host.CreateUserAsync("n@example.com", displayName: "Maria Nobody");

        var result = await SearchAsync(host, "maria");

        Assert.Equal(1, result.TotalCount);
        Assert.Equal(student, Assert.Single(result.Items).Id);
        Assert.Null(result.Items[0].AvatarUrl);
    }

    [Fact]
    public async Task Search_OrdersByDisplayNameThenId_AndPages()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var zed = await host.CreateUserAsync("z@example.com", "Student", displayName: "Zed Test");
        var twinA = await host.CreateUserAsync("t1@example.com", "Student", displayName: "Ana Test");
        var twinB = await host.CreateUserAsync("t2@example.com", "Student", displayName: "Ana Test");

        var first = await SearchAsync(host, "test", pageSize: 2);
        var second = await SearchAsync(host, "test", page: 2, pageSize: 2);

        Assert.Equal(3, first.TotalCount);
        // Ties on the name are broken by ID (PostgreSQL uuid order), so paging is stable.
        Assert.Equal(new[] { twinA, twinB }.Order(), first.Items.Select(item => item.Id).Order());
        Assert.Equal(first.Items, (await SearchAsync(host, "test", pageSize: 2)).Items);
        Assert.Equal(zed, Assert.Single(second.Items).Id);
    }

    private static async Task<(IReadOnlyList<Application.Identity.DTO.StudentOption> Items, int TotalCount)> SearchAsync(
        IdentityTestHost host, string search, int page = 1, int pageSize = 20) =>
        await host.InScopeAsync(provider =>
            provider.GetRequiredService<IIdentityService>().SearchStudentsAsync(search, page, pageSize));
}
