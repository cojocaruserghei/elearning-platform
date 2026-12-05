using System.Globalization;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Notifications.UseCases.Commands.SendDailyDigests;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Notifications;

/// <summary>Sends the morning digest (US2, research R6). Safe to run twice: the second run adds nothing.</summary>
public sealed class DailyDigestJob(
    ISender sender,
    IOptions<NotificationSettings> options,
    ILogger<DailyDigestJob> logger) : IRecurringJob
{
    public const string RecurringJobId = "notifications.daily-digest";
    public const string Cron = "0 7 * * *";

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SendDailyDigestsCommand(options.Value.Digest.BatchSize),
            cancellationToken);

        logger.LogInformation(
            "Daily digest for {DigestDate}: {CreatedCount} created, {SkippedCount} already existed.",
            result.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            result.Created,
            result.Skipped);
    }
}
