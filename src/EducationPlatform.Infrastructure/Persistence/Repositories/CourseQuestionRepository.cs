using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Questions.Models;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.Infrastructure.Persistence.Repositories;

public sealed class CourseQuestionRepository(EducationPlatformDbContext dbContext) : ICourseQuestionRepository
{
    public async Task AddAsync(CourseQuestion question, CancellationToken cancellationToken = default)
    {
        await dbContext.CourseQuestions.AddAsync(question, cancellationToken);
    }

    public async Task AddMessageAsync(CourseQuestionMessage message, CancellationToken cancellationToken = default)
    {
        await dbContext.CourseQuestionMessages.AddAsync(message, cancellationToken);
    }

    public async Task<QuestionListItem?> GetItemAsync(
        Guid courseId,
        Guid questionId,
        CancellationToken cancellationToken = default)
    {
        var items = await ToItemsAsync(
            dbContext.CourseQuestions
                .AsNoTracking()
                .Where(question => question.Id == questionId && question.CourseId == courseId),
            cancellationToken);

        return items.SingleOrDefault();
    }

    public async Task<CourseQuestion?> GetForUpdateAsync(
        Guid courseId,
        Guid questionId,
        CancellationToken cancellationToken = default)
    {
        EnsureInTransaction();

        var rows = await dbContext.CourseQuestions
            .FromSql($"""
                SELECT * FROM "CourseQuestions"
                WHERE "Id" = {questionId} AND "CourseId" = {courseId}
                FOR UPDATE
                """)
            .ToListAsync(cancellationToken);

        return rows.SingleOrDefault();
    }

    public Task<CourseQuestionMessage?> GetMessageAsync(
        Guid questionId,
        Guid messageId,
        CancellationToken cancellationToken = default) =>
        dbContext.CourseQuestionMessages.SingleOrDefaultAsync(
            message => message.Id == messageId && message.QuestionId == questionId,
            cancellationToken);

    public async Task LockStudentAsync(
        Guid courseId,
        Guid studentId,
        CancellationToken cancellationToken = default)
    {
        EnsureInTransaction();

        // Held until the transaction ends. A key that happens to match another lock only makes two requests
        // wait for each other.
        var key = LastBytes(courseId) ^ LastBytes(studentId);
        await dbContext.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({key})", cancellationToken);
    }

    public Task<int> CountWaitingOfStudentAsync(
        Guid courseId,
        Guid studentId,
        CancellationToken cancellationToken = default) =>
        dbContext.CourseQuestions.CountAsync(
            question =>
                question.CourseId == courseId &&
                question.StudentId == studentId &&
                question.Status == QuestionStatus.Waiting,
            cancellationToken);

    public async Task<(IReadOnlyList<QuestionListItem> Items, int TotalCount)> ListForStudentAsync(
        Guid courseId,
        Guid studentId,
        QuestionStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.CourseQuestions
            .AsNoTracking()
            .Where(question => question.CourseId == courseId && question.StudentId == studentId);

        if (status is not null)
        {
            query = query.Where(question => question.Status == status);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await ToItemsAsync(
            query
                .OrderByDescending(question => question.LastMessageAt)
                .ThenBy(question => question.Id)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize),
            cancellationToken);

        return (items, totalCount);
    }

    public async Task<(IReadOnlyList<QuestionListItem> Items, int TotalCount)> ListForTeacherAsync(
        Guid courseId,
        QuestionStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var waiting = WaitingOfEnrolled(courseId);
        var query = status switch
        {
            null => dbContext.CourseQuestions.Where(question => question.CourseId == courseId),
            QuestionStatus.Waiting => waiting,
            _ => dbContext.CourseQuestions.Where(question => question.CourseId == courseId && question.Status == status)
        };

        var totalCount = await query.CountAsync(cancellationToken);

        var waitingIds = waiting.Select(question => question.Id);
        var items = await ToItemsAsync(
            query
                .AsNoTracking()
                .OrderBy(question => waitingIds.Contains(question.Id) ? 0 : 1)
                .ThenBy(question => waitingIds.Contains(question.Id) ? question.WaitingSince : null)
                .ThenByDescending(question => question.LastMessageAt)
                .ThenBy(question => question.Id)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize),
            cancellationToken);

        return (items, totalCount);
    }

    public Task<int> CountWaitingInCourseAsync(Guid courseId, CancellationToken cancellationToken = default) =>
        WaitingOfEnrolled(courseId).CountAsync(cancellationToken);

    public async Task<(IReadOnlyList<CourseQuestionMessage> Messages, bool HasEarlier)> GetMessagesAsync(
        Guid questionId,
        CourseQuestionMessage? before,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.CourseQuestionMessages
            .AsNoTracking()
            .Where(message => message.QuestionId == questionId);

        if (before is not null)
        {
            // Two messages of one question never have the same time (CourseQuestion.NextTime).
            query = query.Where(message => message.SentAt < before.SentAt);
        }

        // One more than asked for tells whether there are earlier ones.
        var newestFirst = await query
            .OrderByDescending(message => message.SentAt)
            .ThenByDescending(message => message.Id)
            .Take(limit + 1)
            .ToListAsync(cancellationToken);

        var messages = newestFirst.Take(limit).Reverse().ToList();
        return (messages, newestFirst.Count > limit);
    }

    public void Remove(CourseQuestion question)
    {
        dbContext.CourseQuestions.Remove(question);
    }

    private IQueryable<CourseQuestion> WaitingOfEnrolled(Guid courseId) =>
        dbContext.CourseQuestions.Where(question =>
            question.CourseId == courseId &&
            question.Status == QuestionStatus.Waiting &&
            dbContext.Enrollments.Any(enrollment =>
                enrollment.CourseId == courseId &&
                enrollment.StudentId == question.StudentId &&
                enrollment.Status == EnrollmentStatus.Active));

    /// <summary>
    /// The questions with their first message and student, in the query's order, and whether their sources still
    /// exist, which takes one more query for each kind among them.
    /// </summary>
    private async Task<IReadOnlyList<QuestionListItem>> ToItemsAsync(
        IQueryable<CourseQuestion> questions,
        CancellationToken cancellationToken)
    {
        var rows = await questions
            .Select(question => new
            {
                Question = question,
                Text = dbContext.CourseQuestionMessages
                    .Where(message => message.QuestionId == question.Id)
                    .OrderBy(message => message.SentAt)
                    .ThenBy(message => message.Id)
                    .Select(message => message.Text)
                    .First(),
                StudentName = dbContext.Users
                    .Where(user => user.Id == question.StudentId)
                    .Select(user => user.DisplayName)
                    .FirstOrDefault(),
                IsEnrolled = dbContext.Enrollments.Any(enrollment =>
                    enrollment.CourseId == question.CourseId &&
                    enrollment.StudentId == question.StudentId &&
                    enrollment.Status == EnrollmentStatus.Active)
            })
            .ToListAsync(cancellationToken);

        var available = await AvailableSourcesAsync(
            rows.Select(row => row.Question.Source).OfType<QuestionSource>().ToList(),
            cancellationToken);

        return rows
            .Select(row => new QuestionListItem(
                row.Question,
                row.Text,
                new QuestionStudent(
                    row.Question.StudentId,
                    string.IsNullOrWhiteSpace(row.StudentName) ? null : row.StudentName,
                    row.IsEnrolled),
                SourceAvailable: row.Question.Source is { } source && available.Contains((source.Kind, source.ItemId))))
            .ToList();
    }

    /// <summary>
    /// The sources that still exist (research R7). It says nothing about who may open them: the item's own page
    /// checks that. Chat messages are never deleted.
    /// </summary>
    private async Task<HashSet<(QuestionSourceKind Kind, Guid ItemId)>> AvailableSourcesAsync(
        IReadOnlyCollection<QuestionSource> sources,
        CancellationToken cancellationToken)
    {
        var available = new HashSet<(QuestionSourceKind, Guid)>();
        foreach (var kind in sources.GroupBy(source => source.Kind, source => source.ItemId))
        {
            var ids = kind.Distinct().ToList();
            var found = kind.Key switch
            {
                QuestionSourceKind.Recording => await dbContext.SessionRecordings
                    .Where(recording => ids.Contains(recording.Id) && recording.Status == RecordingStatus.Ready)
                    .Select(recording => recording.Id)
                    .ToListAsync(cancellationToken),
                QuestionSourceKind.Document => await dbContext.CourseMaterials
                    .Where(material => ids.Contains(material.Id) && material.ScanStatus == ScanStatus.Clean)
                    .Select(material => material.Id)
                    .ToListAsync(cancellationToken),
                QuestionSourceKind.Faq => await dbContext.CourseFaqItems
                    .Where(item => ids.Contains(item.Id))
                    .Select(item => item.Id)
                    .ToListAsync(cancellationToken),
                _ => ids
            };

            available.UnionWith(found.Select(id => (kind.Key, id)));
        }

        return available;
    }

    private void EnsureInTransaction([CallerMemberName] string caller = "")
    {
        if (dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException($"{caller} must run inside a transaction.");
        }
    }

    private static long LastBytes(Guid id) => BinaryPrimitives.ReadInt64LittleEndian(id.ToByteArray().AsSpan(8));
}
