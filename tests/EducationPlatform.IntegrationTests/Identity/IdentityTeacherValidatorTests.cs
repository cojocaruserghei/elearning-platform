using EducationPlatform.Application.Courses.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPlatform.IntegrationTests.Identity;

[Collection(PostgresCollection.Name)]
public sealed class IdentityTeacherValidatorTests(PostgresFixture fixture)
{
    // 005 FR-012.
    [Fact]
    public async Task IsActiveTeacher_OnlyForActiveUsersInTheTeacherRole()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var teacher = await host.CreateUserAsync("teacher@example.com", "Teacher");
        var inactiveTeacher = await host.CreateUserAsync("inactive@example.com", "Teacher", isActive: false);
        var student = await host.CreateUserAsync("student@example.com", "Student");

        Task<bool> Check(Guid userId) =>
            host.InScopeAsync(provider => provider
                .GetRequiredService<ITeacherValidator>()
                .IsActiveTeacherAsync(userId));

        Assert.True(await Check(teacher));
        Assert.False(await Check(inactiveTeacher));
        Assert.False(await Check(student));
        Assert.False(await Check(Guid.NewGuid()));
    }
}
