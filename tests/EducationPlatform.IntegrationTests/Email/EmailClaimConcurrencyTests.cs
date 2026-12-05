using EducationPlatform.Infrastructure.Email;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPlatform.IntegrationTests.Email;

/// <summary>SC-002, FR-004: two processors never send the same email.</summary>
[Collection(PostgresCollection.Name)]
public sealed class EmailClaimConcurrencyTests(PostgresFixture fixture)
{
    private const int EmailCount = 200;

    [Fact]
    public async Task TwoProcessors_SendEachEmailExactlyOnce()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var sender = new CountingEmailSender();
        using var host = EmailTestHost.Create(
            connectionString,
            services => services.AddScoped<IEmailSender>(_ => sender),
            new Dictionary<string, string?> { ["Email:Sending:BatchSize"] = "15" });

        await using (var seed = PostgresFixture.CreateDbContext(connectionString))
        {
            var now = DateTimeOffset.UtcNow;
            for (var i = 0; i < EmailCount; i++)
            {
                seed.OutgoingEmails.Add(OutgoingEmail.Create(
                    "TestEmail", $"user{i}@example.com", null, "en", """{"recipientName":"User"}""", null, now));
            }

            await seed.SaveChangesAsync();
        }

        await Task.WhenAll(RunUntilEmptyAsync(host.Services), RunUntilEmptyAsync(host.Services));

        Assert.Equal(EmailCount, sender.Counts.Count);
        Assert.All(sender.Counts.Values, count => Assert.Equal(1, count));

        await using var check = PostgresFixture.CreateDbContext(connectionString);
        Assert.Equal(EmailCount, await check.OutgoingEmails.CountAsync(e => e.Status == OutgoingEmailStatus.Sent));
        Assert.Equal(0, await check.OutgoingEmails.CountAsync(e => e.ModelJson != null));
    }

    [Fact]
    public async Task ExpiredClaim_IsMarkedInterruptedAndNotSent()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var sender = new CountingEmailSender();
        using var host = EmailTestHost.Create(connectionString, services => services.AddScoped<IEmailSender>(_ => sender));
        var now = DateTimeOffset.UtcNow;

        await using (var seed = PostgresFixture.CreateDbContext(connectionString))
        {
            seed.OutgoingEmails.Add(OutgoingEmail.Create(
                "TestEmail", "ana@example.com", null, "en", """{"recipientName":"Ana"}""", null, now.AddMinutes(-10)));
            await seed.SaveChangesAsync();
        }

        using (var scope = host.Services.CreateScope())
        {
            // A processor claimed the row and then died: its lock has already passed.
            var store = scope.ServiceProvider.GetRequiredService<IOutgoingEmailStore>();
            Assert.Single(await store.ClaimDueAsync(10, now, now.AddSeconds(-1), CancellationToken.None));
        }

        using (var scope = host.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<SweepDueEmails>().RunAsync(CancellationToken.None);
        }

        Assert.Empty(sender.Counts);

        await using var check = PostgresFixture.CreateDbContext(connectionString);
        var email = await check.OutgoingEmails.SingleAsync();
        Assert.Equal(OutgoingEmailStatus.Failed, email.Status);
        Assert.Equal(OutgoingEmail.InterruptedError, email.LastError);
        Assert.Null(email.ModelJson);
        Assert.Null(email.LockedUntil);
    }

    [Fact]
    public async Task Sweep_SendsPendingRowsWithNoJobQueued()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var sender = new CountingEmailSender();
        using var host = EmailTestHost.Create(connectionString, services => services.AddScoped<IEmailSender>(_ => sender));

        await using (var seed = PostgresFixture.CreateDbContext(connectionString))
        {
            seed.OutgoingEmails.Add(OutgoingEmail.Create(
                "TestEmail", "ana@example.com", null, "ro", """{"recipientName":"Ana"}""", null, DateTimeOffset.UtcNow));
            await seed.SaveChangesAsync();
        }

        using (var scope = host.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<SweepDueEmails>().RunAsync(CancellationToken.None);
        }

        Assert.Single(sender.Counts);
        await using var check = PostgresFixture.CreateDbContext(connectionString);
        Assert.Equal(OutgoingEmailStatus.Sent, (await check.OutgoingEmails.SingleAsync()).Status);
    }

    private static async Task RunUntilEmptyAsync(IServiceProvider services)
    {
        while (true)
        {
            using var scope = services.CreateScope();
            var result = await scope.ServiceProvider.GetRequiredService<EmailProcessor>().ProcessDueAsync(CancellationToken.None);
            if (result.Claimed == 0)
            {
                return;
            }
        }
    }
}
