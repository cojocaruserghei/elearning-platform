using EducationPlatform.Infrastructure.Notifications;
using EducationPlatform.Infrastructure.Persistence;
using EducationPlatform.IntegrationTests.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPlatform.IntegrationTests.Notifications;

/// <summary>014 SC-002, research R8: notification emails use the saved language.</summary>
[Collection(PostgresCollection.Name)]
public sealed class RecipientDirectoryTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Recipients_CarryTheirPreferredLanguage()
    {
        await using var host = await IdentityTestHost.CreateAsync(fixture);
        var romanian = await host.CreateUserAsync("ro@example.com", "Student");
        var unset = await host.CreateUserAsync("none@example.com", "Student");
        await host.UsersAsync(async users =>
        {
            var user = (await users.FindByIdAsync(romanian.ToString()))!;
            user.PreferredLanguage = "ro";
            return await users.UpdateAsync(user);
        });

        var recipients = await host.InScopeAsync(provider =>
            new RecipientDirectory(provider.GetRequiredService<EducationPlatformDbContext>())
                .GetActiveRecipientsAsync([romanian, unset]));

        Assert.Equal("ro", recipients.Single(r => r.UserId == romanian).PreferredLanguage);
        Assert.Null(recipients.Single(r => r.UserId == unset).PreferredLanguage);
    }
}
