using EducationPlatform.Application.Common.Email;
using EducationPlatform.Application.Identity;
using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Emails;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Infrastructure.Email;
using EducationPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPlatform.IntegrationTests.Identity;

// 023 research R5, R6; data-model.md ApplicationUser, External sign-in connection.
[Collection(PostgresCollection.Name)]
public sealed class IdentityServiceExternalLoginTests(PostgresFixture fixture)
{
    private const string Google = ExternalLoginProviders.Google;

    [Fact]
    public async Task CreateStudentWithLogin_CreatesAStudentWithNoPasswordAndTheLogin()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);

        var userId = await host.IdentityAsync(identity =>
            identity.CreateStudentWithLoginAsync("new@example.com", "Ana Popescu", "ro", Google, "sub-1"));

        Assert.NotNull(userId);
        var user = await host.GetUserAsync(userId.Value);
        Assert.Null(user.PasswordHash);
        Assert.True(user.EmailConfirmed);
        Assert.True(user.IsActive);
        Assert.Equal("Ana Popescu", user.DisplayName);
        Assert.Equal("ro", user.PreferredLanguage);
        Assert.Equal(["Student"], await host.GetRolesAsync(userId.Value));

        var found = await host.IdentityAsync(identity => identity.FindByLoginAsync(Google, "sub-1"));
        Assert.Equal(userId, found?.Id);
        Assert.True(await host.IdentityAsync(identity => identity.HasLoginAsync(userId.Value, Google)));

        // BR-003: no password, so a password sign-in fails.
        Assert.Null(await host.IdentityAsync(identity =>
            identity.CheckPasswordAsync("new@example.com", IdentityTestHost.Password)));
    }

    [Fact]
    public async Task CreateStudentWithLogin_DuplicateEmailOrLogin_ReturnsNullAndCreatesNothing()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        await host.CreateUserAsync("taken@example.com", "Teacher");
        var first = await host.IdentityAsync(identity =>
            identity.CreateStudentWithLoginAsync("first@example.com", "First", "en", Google, "sub-1"));
        Assert.NotNull(first);

        var sameEmail = await host.IdentityAsync(identity =>
            identity.CreateStudentWithLoginAsync("TAKEN@example.com", "Someone", "en", Google, "sub-2"));
        var sameLogin = await host.IdentityAsync(identity =>
            identity.CreateStudentWithLoginAsync("other@example.com", "Other", "en", Google, "sub-1"));

        Assert.Null(sameEmail);
        Assert.Null(sameLogin);
        Assert.Null(await host.IdentityAsync(identity => identity.FindByLoginAsync(Google, "sub-2")));
        Assert.Null(await host.IdentityAsync(identity => identity.FindByEmailAsync("other@example.com")));
    }

    [Fact]
    public async Task FindByEmail_IgnoresCaseAndSpaces_AndReportsTheAccount()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var userId = await host.CreateUserAsync("Person@Example.com", "Teacher", isActive: false, displayName: "Tom");

        var account = await host.IdentityAsync(identity => identity.FindByEmailAsync(" person@example.com "));

        Assert.Equal(new ExternalAccount(userId, "Person@Example.com", "Tom", false, null), account);
        Assert.Null(await host.IdentityAsync(identity => identity.FindByLoginAsync(Google, "unknown")));
        Assert.False(await host.IdentityAsync(identity => identity.HasLoginAsync(userId, Google)));
    }

    // Research R6: the queued e-mail and the login are stored by one save.
    [Fact]
    public async Task AddLogin_StoresTheQueuedEmailWithTheLogin()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var userId = await host.CreateUserAsync("teacher@example.com", "Teacher");

        var outcome = await host.InScopeAsync(async provider =>
        {
            Enqueue(provider);
            return await provider.GetRequiredService<IIdentityService>().AddLoginAsync(userId, Google, "sub-1");
        });

        Assert.Equal(ExternalLoginOutcome.Added, outcome);
        Assert.Equal(userId, (await host.IdentityAsync(identity => identity.FindByLoginAsync(Google, "sub-1")))?.Id);
        Assert.Equal(1, await CountEmailsAsync(host));

        // FR-010: the password still works.
        Assert.Equal(userId, await host.IdentityAsync(identity =>
            identity.CheckPasswordAsync("teacher@example.com", IdentityTestHost.Password)));
    }

    [Fact]
    public async Task AddLogin_LoginTakenByAnotherAccount_IsDuplicateAndStoresNeitherRow()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var owner = await host.CreateUserAsync("owner@example.com", "Student");
        var other = await host.CreateUserAsync("other@example.com", "Student");
        Assert.Equal(
            ExternalLoginOutcome.Added,
            await host.IdentityAsync(identity => identity.AddLoginAsync(owner, Google, "sub-1")));

        var outcome = await host.InScopeAsync(async provider =>
        {
            Enqueue(provider);
            var result = await provider.GetRequiredService<IIdentityService>().AddLoginAsync(other, Google, "sub-1");

            // A later save in the same request must not store the discarded e-mail.
            await provider.GetRequiredService<EducationPlatformDbContext>().SaveChangesAsync();
            return result;
        });

        Assert.Equal(ExternalLoginOutcome.Duplicate, outcome);
        Assert.False(await host.IdentityAsync(identity => identity.HasLoginAsync(other, Google)));
        Assert.Equal(0, await CountEmailsAsync(host));
    }

    private static void Enqueue(IServiceProvider provider) =>
        new EfEmailOutbox(
                provider.GetRequiredService<EducationPlatformDbContext>(),
                new NoOpJobScheduler(),
                TimeProvider.System)
            .Enqueue(
                new GoogleAccountConnectedEmail("Tom", "teacher@example.com", "2026-12-08 09:30"),
                new EmailRecipient("teacher@example.com", "Tom"),
                new EmailOptions("en"));

    private static Task<int> CountEmailsAsync(IdentityTestHost host) =>
        host.InScopeAsync(provider =>
            provider.GetRequiredService<EducationPlatformDbContext>().OutgoingEmails.CountAsync());
}
