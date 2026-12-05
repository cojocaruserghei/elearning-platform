using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Identity.UseCases.Queries.ListTeachers;

namespace EducationPlatform.IntegrationTests.Identity;

/// <summary>
/// 007 FR-010 against PostgreSQL: the real handler over the real identity service lists only active
/// users in the Teacher role.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class ListTeachersTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Handle_ListsOnlyActiveTeachers()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var maria = await host.CreateUserAsync("maria@example.com", "Teacher", displayName: "Maria Popescu");
        var ion = await host.CreateUserAsync("ion@example.com", "Teacher", displayName: "Ion Rusu");
        await host.CreateUserAsync("former@example.com", "Teacher", isActive: false, displayName: "Former Teacher");
        await host.CreateUserAsync("student@example.com", "Student", displayName: "A Student");
        var admin = await host.CreateUserAsync("admin@example.com", "Admin", displayName: "The Admin");

        var result = await host.IdentityAsync(identity =>
            new ListTeachersQueryHandler(new AdminUser(admin), identity)
                .Handle(new ListTeachersQuery(null, 1, 20), CancellationToken.None));

        Assert.True(result.Succeeded);
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(
            new[] { ion, maria }.Order(),
            result.Items!.Select(teacher => teacher.Id).Order());
        Assert.Equal(
            ["Ion Rusu", "Maria Popescu"],
            result.Items!.Select(teacher => teacher.DisplayName).Order());
    }

    [Fact]
    public async Task Handle_SearchNarrowsByDisplayNameOrEmail()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var maria = await host.CreateUserAsync("maria@example.com", "Teacher", displayName: "Maria Popescu");
        await host.CreateUserAsync("ion@example.com", "Teacher", displayName: "Ion Rusu");
        var admin = await host.CreateUserAsync("admin@example.com", "Admin");

        var byName = await host.IdentityAsync(identity =>
            new ListTeachersQueryHandler(new AdminUser(admin), identity)
                .Handle(new ListTeachersQuery("popes", 1, 20), CancellationToken.None));
        var byEmail = await host.IdentityAsync(identity =>
            new ListTeachersQueryHandler(new AdminUser(admin), identity)
                .Handle(new ListTeachersQuery("MARIA@", 1, 20), CancellationToken.None));

        Assert.Equal(maria, Assert.Single(byName.Items!).Id);
        Assert.Equal(maria, Assert.Single(byEmail.Items!).Id);
    }

    private sealed class AdminUser(Guid userId) : ICurrentUser
    {
        public Guid? UserId => userId;

        public bool IsAuthenticated => true;

        public IReadOnlyCollection<string> Roles => ["Admin"];

        public bool IsInRole(string role) => role == "Admin";
    }
}
