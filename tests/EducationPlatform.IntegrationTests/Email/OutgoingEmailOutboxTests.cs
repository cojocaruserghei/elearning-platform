using EducationPlatform.Application.Common.Email;
using EducationPlatform.Application.Common.Email.Messages;
using EducationPlatform.Infrastructure.Email;
using EducationPlatform.Infrastructure.Identity;
using EducationPlatform.Infrastructure.Jobs;
using EducationPlatform.Infrastructure.Persistence;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPlatform.IntegrationTests.Email;

/// <summary>US1 scenarios 1 and 2: an email is stored by the caller's own save, or not at all.</summary>
[Collection(PostgresCollection.Name)]
public sealed class OutgoingEmailOutboxTests(PostgresFixture fixture)
{
    [Fact]
    public async Task EnqueueThenSave_StoresTheRowAndHandsTheSendJobOver()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        using var host = EmailTestHost.Create(connectionString);
        Guid emailId;

        using (var scope = host.Services.CreateScope())
        {
            var outbox = scope.ServiceProvider.GetRequiredService<IEmailOutbox>();
            var context = scope.ServiceProvider.GetRequiredService<EducationPlatformDbContext>();

            emailId = outbox.Enqueue(new TestEmail("Ana"), new EmailRecipient("ana@example.com"), new EmailOptions("ru"));
            context.Users.Add(NewUser("same-save"));
            await context.SaveChangesAsync();
        }

        await using var check = PostgresFixture.CreateDbContext(connectionString);
        var email = await check.OutgoingEmails.SingleAsync();
        Assert.Equal(emailId, email.Id);
        Assert.Equal(OutgoingEmailStatus.Pending, email.Status);
        Assert.Equal("ru", email.Language);
        Assert.Contains("\"recipientName\"", email.ModelJson);
        Assert.Equal(1, await check.Users.CountAsync());
        Assert.Equal(1, host.Storage.GetMonitoringApi().EnqueuedCount("default"));
    }

    [Fact]
    public async Task EnqueueThenFailingSave_StoresNothingAndHandsNoJobOver()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        using var host = EmailTestHost.Create(connectionString);

        await using (var seed = PostgresFixture.CreateDbContext(connectionString))
        {
            seed.Users.Add(NewUser("taken"));
            await seed.SaveChangesAsync();
        }

        using (var scope = host.Services.CreateScope())
        {
            var outbox = scope.ServiceProvider.GetRequiredService<IEmailOutbox>();
            var context = scope.ServiceProvider.GetRequiredService<EducationPlatformDbContext>();
            var scheduler = scope.ServiceProvider.GetRequiredService<HangfireJobScheduler>();

            outbox.Enqueue(new TestEmail("Ana"), new EmailRecipient("ana@example.com"));
            // The user name is already taken: a unique violation fails the whole save.
            context.Users.Add(NewUser("taken"));

            await Assert.ThrowsAnyAsync<Exception>(() => context.SaveChangesAsync());
            Assert.Equal(0, scheduler.PendingCount);
        }

        await using var check = PostgresFixture.CreateDbContext(connectionString);
        Assert.Equal(0, await check.OutgoingEmails.CountAsync());
        Assert.Equal(0, host.Storage.GetMonitoringApi().EnqueuedCount("default"));
    }

    private static ApplicationUser NewUser(string name) => new()
    {
        Id = Guid.NewGuid(),
        UserName = name,
        NormalizedUserName = name.ToUpperInvariant(),
        Email = $"{Guid.NewGuid():N}@example.test",
        DisplayName = "Test user",
    };
}
