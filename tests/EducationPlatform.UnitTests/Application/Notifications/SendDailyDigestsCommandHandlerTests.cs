using System.Text.Json;
using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Notifications;
using EducationPlatform.Application.Notifications.Emails;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Application.Notifications.Services;
using EducationPlatform.Application.Notifications.UseCases.Commands.SendDailyDigests;
using EducationPlatform.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;

namespace EducationPlatform.UnitTests.Application.Notifications;

public sealed class SendDailyDigestsCommandHandlerTests
{
    private static readonly DateTimeOffset RunAt = new(2026, 12, 5, 7, 0, 5, TimeSpan.Zero);
    private static readonly DateTimeOffset Today = new(2026, 12, 5, 0, 0, 0, TimeSpan.Zero);

    private readonly FakeNotificationRepository repository = new();
    private readonly FakeRecipientDirectory directory = new();
    private readonly RecordingEmailOutbox outbox = new();
    private readonly FakeDigestQuery query = new();
    private readonly TestClock clock = new(RunAt);
    private readonly DigestUnitOfWork unitOfWork;

    public SendDailyDigestsCommandHandlerTests()
    {
        unitOfWork = new DigestUnitOfWork(repository, outbox);
    }

    [Fact]
    public async Task Handle_AsksForTodayFrom0700ToMidnight_InUtc()
    {
        clock.Now = new DateTimeOffset(2026, 12, 5, 9, 30, 0, TimeSpan.FromHours(2));

        await Handler().Handle(new SendDailyDigestsCommand(), CancellationToken.None);

        Assert.Equal(Today.AddHours(7), query.From);
        Assert.Equal(Today.AddDays(1), query.To);
    }

    [Fact]
    public async Task Handle_RunAfterMidnight_CoversTheNewDay()
    {
        clock.Now = new DateTimeOffset(2026, 12, 6, 0, 30, 0, TimeSpan.Zero);
        query.Entries.Add(Entry(directory.Add("Ana").UserId));

        var result = await Handler().Handle(new SendDailyDigestsCommand(), CancellationToken.None);

        Assert.Equal(Today.AddDays(1).AddHours(7), query.From);
        Assert.Equal(Today.AddDays(2), query.To);
        Assert.Equal(new DateOnly(2026, 12, 6), result.Date);
        Assert.EndsWith(":2026-12-06", Assert.Single(repository.Rows).DedupKey);
    }

    [Fact]
    public async Task Handle_AddsOneDigestPerUser_WithKeyPayloadAndEmail()
    {
        var teacher = directory.Add("Ana");
        var course = Guid.NewGuid();
        query.Entries.Add(new DigestEntry(
            teacher.UserId,
            [Item(course, "Algebra", "Lesson 1", hour: 9), Item(course, "Algebra", "Lesson 2", hour: 13)],
            []));

        var result = await Handler().Handle(new SendDailyDigestsCommand(), CancellationToken.None);

        Assert.Equal(new SendDailyDigestsResult(new DateOnly(2026, 12, 5), 1, 0), result);
        var row = Assert.Single(repository.Rows);
        Assert.Equal(NotificationType.DailyDigest, row.Type);
        Assert.Equal($"digest:{teacher.UserId}:2026-12-05", row.DedupKey);
        Assert.Equal(1, unitOfWork.Saves);

        using var payload = JsonDocument.Parse(row.PayloadJson);
        Assert.Equal("2026-12-05", payload.RootElement.GetProperty("date").GetString());
        Assert.Equal(2, payload.RootElement.GetProperty("teaching").GetArrayLength());
        Assert.Equal(0, payload.RootElement.GetProperty("attending").GetArrayLength());

        var email = Assert.IsType<DailyDigestEmail>(Assert.Single(outbox.Queued).Message);
        Assert.Equal("Ana", email.RecipientName);
        Assert.Equal("2026-12-05", email.Date);
        Assert.Equal(["09:00", "13:00"], email.Teaching.Select(item => item.StartsAt));
        Assert.Equal("10:00", email.Teaching[0].EndsAt);
        Assert.Empty(email.Attending);
    }

    [Fact]
    public async Task Handle_UserWhoTurnedEmailOff_GetsTheDigestInTheAppOnly()
    {
        var student = directory.Add("Ion", emailEnabled: false);
        query.Entries.Add(new DigestEntry(student.UserId, [], [Item(Guid.NewGuid(), "Physics", "Lab", hour: 8)]));

        await Handler().Handle(new SendDailyDigestsCommand(), CancellationToken.None);

        Assert.Single(repository.Rows);
        Assert.Empty(outbox.Queued);
    }

    [Fact]
    public async Task Handle_NoSessionsToday_SavesNothing()
    {
        var result = await Handler().Handle(new SendDailyDigestsCommand(), CancellationToken.None);

        Assert.Equal(new SendDailyDigestsResult(new DateOnly(2026, 12, 5), 0, 0), result);
        Assert.Equal(0, unitOfWork.Saves);
    }

    [Fact]
    public async Task Handle_SecondRun_SkipsUsersWhoseDigestExists()
    {
        var ana = directory.Add("Ana");
        var ion = directory.Add("Ion");
        query.Entries.Add(Entry(ana.UserId));
        query.Entries.Add(Entry(ion.UserId));
        repository.ExistingDedupKeys.Add($"digest:{ana.UserId}:2026-12-05");

        var result = await Handler().Handle(new SendDailyDigestsCommand(), CancellationToken.None);

        Assert.Equal(1, result.Created);
        Assert.Equal(1, result.Skipped);
        Assert.Equal(ion.UserId, Assert.Single(repository.Rows).UserId);
        Assert.Single(outbox.Queued);
    }

    [Fact]
    public async Task Handle_SavesInBatches()
    {
        for (var i = 0; i < 5; i++)
        {
            query.Entries.Add(Entry(directory.Add($"User{i}").UserId));
        }

        var result = await Handler().Handle(new SendDailyDigestsCommand(BatchSize: 2), CancellationToken.None);

        Assert.Equal(5, result.Created);
        Assert.Equal(3, unitOfWork.Saves);
        Assert.Equal(5, repository.Rows.Count);
    }

    [Fact]
    public async Task Handle_AnotherRunAddedADigestMeanwhile_RetriesOneByOne_AndSkipsIt()
    {
        var ana = directory.Add("Ana");
        var ion = directory.Add("Ion");
        var eva = directory.Add("Eva");
        query.Entries.Add(Entry(ana.UserId));
        query.Entries.Add(Entry(ion.UserId));
        query.Entries.Add(Entry(eva.UserId));
        unitOfWork.TakenKeys.Add($"digest:{ion.UserId}:2026-12-05");

        var result = await Handler().Handle(new SendDailyDigestsCommand(), CancellationToken.None);

        Assert.Equal(2, result.Created);
        Assert.Equal(1, result.Skipped);
        Assert.Equal(
            new[] { ana.UserId, eva.UserId }.Order(),
            repository.Rows.Select(row => row.UserId).Order());
        Assert.Equal(2, outbox.Queued.Count);
        Assert.DoesNotContain(outbox.Queued, queued => queued.To.Address == ion.Email);
    }

    [Fact]
    public async Task Handle_OtherUniqueViolation_IsNotSwallowed()
    {
        query.Entries.Add(Entry(directory.Add("Ana").UserId));
        unitOfWork.FailWith = new UniqueConstraintViolationException("IX_Something_Else", new InvalidOperationException());

        await Assert.ThrowsAsync<UniqueConstraintViolationException>(
            () => Handler().Handle(new SendDailyDigestsCommand(), CancellationToken.None));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(500, true)]
    [InlineData(501, false)]
    public void Validator_BatchSize_Is1To500(int batchSize, bool valid)
    {
        var result = new SendDailyDigestsCommandValidator().Validate(new SendDailyDigestsCommand(batchSize));

        Assert.Equal(valid, result.IsValid);
    }

    private SendDailyDigestsCommandHandler Handler() =>
        new(
            query,
            repository,
            new NotificationPublisher(
                repository,
                directory,
                outbox,
                new FakeUnsubscribeLinks(),
                new RecordingJobScheduler(),
                clock,
                NullLogger<NotificationPublisher>.Instance),
            unitOfWork,
            clock);

    private static DigestEntry Entry(Guid userId) =>
        new(userId, [], [Item(Guid.NewGuid(), "Algebra", "Lesson", hour: 10)]);

    private static DigestSessionItem Item(Guid courseId, string course, string session, int hour) =>
        new(courseId, course, Guid.NewGuid(), session, Today.AddHours(hour), Today.AddHours(hour + 1));

    private sealed class FakeDigestQuery : IDailyDigestQuery
    {
        public List<DigestEntry> Entries { get; } = [];

        public DateTimeOffset From { get; private set; }

        public DateTimeOffset To { get; private set; }

        public Task<IReadOnlyList<DigestEntry>> GetDigestAsync(
            DateTimeOffset from,
            DateTimeOffset to,
            CancellationToken cancellationToken = default)
        {
            From = from;
            To = to;
            return Task.FromResult<IReadOnlyList<DigestEntry>>(Entries);
        }
    }

    /// <summary>
    /// Saves what the fakes hold since the last save; refuses a save holding a key in
    /// <see cref="TakenKeys"/> like the unique index would, and forgets unsaved rows and emails on discard.
    /// </summary>
    private sealed class DigestUnitOfWork(FakeNotificationRepository repository, RecordingEmailOutbox outbox) : IUnitOfWork
    {
        private int savedRows;
        private int savedEmails;

        public HashSet<string> TakenKeys { get; } = new(StringComparer.Ordinal);

        public Exception? FailWith { get; set; }

        public int Saves { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            if (FailWith is not null)
            {
                throw FailWith;
            }

            if (repository.Rows.Skip(savedRows).Any(row => row.DedupKey is { } key && TakenKeys.Contains(key)))
            {
                throw new UniqueConstraintViolationException(
                    NotificationConstraints.DedupKeyIndex,
                    new InvalidOperationException("duplicate key"));
            }

            var count = repository.Rows.Count - savedRows;
            savedRows = repository.Rows.Count;
            savedEmails = outbox.Queued.Count;
            Saves++;
            return Task.FromResult(count);
        }

        public Task<T> ExecuteInTransactionAsync<T>(
            Func<CancellationToken, Task<T>> work,
            CancellationToken cancellationToken = default) =>
            work(cancellationToken);

        public void DiscardChanges()
        {
            repository.Rows.RemoveRange(savedRows, repository.Rows.Count - savedRows);
            outbox.Queued.RemoveRange(savedEmails, outbox.Queued.Count - savedEmails);
        }
    }
}
