using EducationPlatform.Infrastructure.Email;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EducationPlatform.IntegrationTests.Email;

/// <summary>FR-008: Sent and Failed emails are deleted after <c>Email:Retention</c>.</summary>
[Collection(PostgresCollection.Name)]
public sealed class OutgoingEmailCleanupTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Cleanup_DeletesOnlyFinishedRowsPastRetention()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        using var host = EmailTestHost.Create(connectionString);
        var now = DateTimeOffset.UtcNow;
        var old = now.AddDays(-31);
        var recent = now.AddDays(-29);

        var oldSent = Finished(old, sent: true);
        var oldFailed = Finished(old, sent: false);
        var recentSent = Finished(recent, sent: true);
        var oldPending = New(old);
        var retryPending = New(old);
        retryPending.Claim(old.AddMinutes(5));
        retryPending.ScheduleRetry("IOException", now.AddMinutes(1), old);

        await using (var seed = PostgresFixture.CreateDbContext(connectionString))
        {
            seed.OutgoingEmails.AddRange(oldSent, oldFailed, recentSent, oldPending, retryPending);
            await seed.SaveChangesAsync();
        }

        using (var scope = host.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<CleanupOutgoingEmails>().RunAsync(CancellationToken.None);
        }

        await using var check = PostgresFixture.CreateDbContext(connectionString);
        var remaining = await check.OutgoingEmails.Select(e => e.Id).ToListAsync();
        Assert.Equal(
            new[] { recentSent.Id, oldPending.Id, retryPending.Id }.OrderBy(id => id),
            remaining.OrderBy(id => id));
    }

    private static OutgoingEmail New(DateTimeOffset createdAt) =>
        OutgoingEmail.Create("TestEmail", "ana@example.com", null, "en", """{"recipientName":"Ana"}""", null, createdAt);

    private static OutgoingEmail Finished(DateTimeOffset at, bool sent)
    {
        var email = New(at);
        email.Claim(at.AddMinutes(5));
        if (sent)
        {
            email.MarkSent(at);
        }
        else
        {
            email.MarkFailed("SmtpCommandException 550", at);
        }

        return email;
    }
}
