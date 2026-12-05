using System.Globalization;
using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Notifications.Emails;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Domain.Enums;
using MediatR;
using INotificationPublisher = EducationPlatform.Application.Notifications.Interfaces.INotificationPublisher;

namespace EducationPlatform.Application.Notifications.UseCases.Commands.SendDailyDigests;

/// <summary>
/// The morning digest (US2, FR-003, research R6). For the run's UTC date D, users with sessions from
/// D 07:00 to D+1 00:00 get one <c>DailyDigest</c> each, keyed <c>digest:{userId}:{D}</c>, so a second
/// run that day adds nothing. Users whose key exists are skipped first; a run racing another one falls
/// back to one user per save and skips the duplicates.
/// </summary>
public sealed class SendDailyDigestsCommandHandler(
    IDailyDigestQuery digestQuery,
    INotificationRepository notifications,
    INotificationPublisher publisher,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<SendDailyDigestsCommand, SendDailyDigestsResult>
{
    public static readonly TimeSpan WindowStart = TimeSpan.FromHours(7);

    public async Task<SendDailyDigestsResult> Handle(
        SendDailyDigestsCommand request,
        CancellationToken cancellationToken)
    {
        var day = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var midnight = new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var date = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        var entries = await digestQuery.GetDigestAsync(midnight + WindowStart, midnight.AddDays(1), cancellationToken);
        if (entries.Count == 0)
        {
            return new SendDailyDigestsResult(day, 0, 0);
        }

        var existing = await notifications.GetExistingDedupKeysAsync(
            entries.Select(entry => DedupKey(entry.UserId, date)).ToList(),
            cancellationToken);

        var pending = entries.Where(entry => !existing.Contains(DedupKey(entry.UserId, date))).ToList();
        var created = 0;
        var skipped = entries.Count - pending.Count;

        foreach (var chunk in pending.Chunk(request.BatchSize))
        {
            try
            {
                foreach (var entry in chunk)
                {
                    await PublishAsync(entry, date, cancellationToken);
                }

                await unitOfWork.SaveChangesAsync(cancellationToken);
                created += chunk.Length;
            }
            catch (UniqueConstraintViolationException exception)
                when (exception.ConstraintName == NotificationConstraints.DedupKeyIndex)
            {
                // Another run added some of these meanwhile: retry one user at a time.
                unitOfWork.DiscardChanges();

                foreach (var entry in chunk)
                {
                    if (await TryPublishOneAsync(entry, date, cancellationToken))
                    {
                        created++;
                    }
                    else
                    {
                        skipped++;
                    }
                }
            }

            // Saved rows aren't needed again; keep the unit of work small.
            unitOfWork.DiscardChanges();
        }

        return new SendDailyDigestsResult(day, created, skipped);
    }

    private async Task<bool> TryPublishOneAsync(DigestEntry entry, string date, CancellationToken cancellationToken)
    {
        try
        {
            await PublishAsync(entry, date, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (UniqueConstraintViolationException exception)
            when (exception.ConstraintName == NotificationConstraints.DedupKeyIndex)
        {
            unitOfWork.DiscardChanges();
            return false;
        }
    }

    private Task PublishAsync(DigestEntry entry, string date, CancellationToken cancellationToken) =>
        publisher.PublishAsync(
            new NotificationRequest(
                NotificationType.DailyDigest,
                [entry.UserId],
                new DailyDigestPayload(date, entry.Teaching, entry.Attending),
                recipient => NotificationEmail.Of(new DailyDigestEmail(
                    recipient.DisplayName,
                    date,
                    entry.Teaching.Select(ToEmailItem).ToList(),
                    entry.Attending.Select(ToEmailItem).ToList())),
                DedupKey: recipient => DedupKey(recipient.UserId, date)),
            cancellationToken);

    public static string DedupKey(Guid userId, string date) => $"digest:{userId}:{date}";

    private static DigestEmailItem ToEmailItem(DigestSessionItem item) =>
        new(
            item.CourseId,
            item.CourseTitle,
            item.SessionTitle,
            EmailTimes.Time(item.StartsAt),
            EmailTimes.Time(item.EndsAt));
}
