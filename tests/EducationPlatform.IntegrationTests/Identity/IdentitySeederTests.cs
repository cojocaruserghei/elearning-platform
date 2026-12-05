using EducationPlatform.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPlatform.IntegrationTests.Identity;

[Collection(PostgresCollection.Name)]
public sealed class IdentitySeederTests(PostgresFixture fixture)
{
    private static readonly Dictionary<string, string?> DevelopmentUsers = new()
    {
        ["Identity:DevelopmentUsers:0:Email"] = "dev-admin@example.com",
        ["Identity:DevelopmentUsers:0:Password"] = IdentityTestHost.Password,
        ["Identity:DevelopmentUsers:0:Role"] = "Admin",
        ["Identity:DevelopmentUsers:0:DisplayName"] = "Dev Admin",
        ["Identity:DevelopmentUsers:1:Email"] = "dev-teacher@example.com",
        ["Identity:DevelopmentUsers:1:Password"] = IdentityTestHost.Password,
        ["Identity:DevelopmentUsers:1:Role"] = "Teacher",
    };

    // 005 FR-010.
    [Fact]
    public async Task Seed_OutsideDevelopment_CreatesRolesButNoUsers()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture, "Production", DevelopmentUsers);

        var roles = await host.InScopeAsync(provider => Task.FromResult(provider
            .GetRequiredService<RoleManager<IdentityRole<Guid>>>()
            .Roles.Select(role => role.Name!).OrderBy(name => name).ToList()));

        Assert.Equal(["Admin", "Student", "Teacher"], roles);
        Assert.Null(await host.UsersAsync(users => users.FindByEmailAsync("dev-admin@example.com")));
    }

    // 005 Gap 2: seeded users get a display name, from configuration or the email.
    [Fact]
    public async Task Seed_InDevelopment_CreatesUsersWithRolesAndDisplayNames()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture, "Development", DevelopmentUsers);

        var admin = await host.UsersAsync(users => users.FindByEmailAsync("dev-admin@example.com"));
        var teacher = await host.UsersAsync(users => users.FindByEmailAsync("dev-teacher@example.com"));

        Assert.Equal("Dev Admin", admin!.DisplayName);
        Assert.Equal("dev-teacher@example.com", teacher!.DisplayName);
        Assert.True(admin.EmailConfirmed);
        Assert.Equal(["Admin"], await host.GetRolesAsync(admin.Id));
        Assert.Equal(["Teacher"], await host.GetRolesAsync(teacher.Id));
    }

    [Fact]
    public async Task Seed_ExistingDevelopmentUserWithoutDisplayName_GetsOne()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture, "Development", DevelopmentUsers);
        var admin = await host.UsersAsync(users => users.FindByEmailAsync("dev-admin@example.com"));

        await host.UsersAsync(async users =>
        {
            var user = (await users.FindByIdAsync(admin!.Id.ToString()))!;
            user.DisplayName = string.Empty;
            return await users.UpdateAsync(user);
        });

        await host.InScopeAsync(provider => provider.GetRequiredService<IdentitySeeder>().SeedAsync());

        Assert.Equal("Dev Admin", (await host.GetUserAsync(admin!.Id)).DisplayName);
    }
}
