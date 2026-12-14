using EducationPlatform.Application.Courses.Questions.Models;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Courses.Interfaces;

/// <summary>Students' questions and their messages (029 research R4, R5, R10).</summary>
public interface ICourseQuestionRepository
{
    Task AddAsync(CourseQuestion question, CancellationToken cancellationToken = default);

    Task AddMessageAsync(CourseQuestionMessage message, CancellationToken cancellationToken = default);

    /// <summary>One question with its first message and student, or null when it isn't in the course.</summary>
    Task<QuestionListItem?> GetItemAsync(
        Guid courseId,
        Guid questionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The question to change, locked until the transaction ends, so the writes of one conversation happen
    /// one after another (research R4). It must run inside a transaction.
    /// </summary>
    Task<CourseQuestion?> GetForUpdateAsync(
        Guid courseId,
        Guid questionId,
        CancellationToken cancellationToken = default);

    Task<CourseQuestionMessage?> GetMessageAsync(
        Guid questionId,
        Guid messageId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Makes a student's new questions in one course wait for each other, so two can't both take the last
    /// place (research R5). It must run inside a transaction.
    /// </summary>
    Task LockStudentAsync(Guid courseId, Guid studentId, CancellationToken cancellationToken = default);

    Task<int> CountWaitingOfStudentAsync(
        Guid courseId,
        Guid studentId,
        CancellationToken cancellationToken = default);

    /// <summary>The student's own questions, newest message first.</summary>
    Task<(IReadOnlyList<QuestionListItem> Items, int TotalCount)> ListForStudentAsync(
        Guid courseId,
        Guid studentId,
        QuestionStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Every question of the course: waiting ones of enrolled students first, the longest waiting first, then
    /// the others, newest message first. The Waiting filter leaves out students who are no longer enrolled.
    /// </summary>
    Task<(IReadOnlyList<QuestionListItem> Items, int TotalCount)> ListForTeacherAsync(
        Guid courseId,
        QuestionStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>Waiting questions of enrolled students.</summary>
    Task<int> CountWaitingInCourseAsync(Guid courseId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The newest messages, or the newest before <paramref name="before"/>, oldest first, and whether there
    /// are earlier ones.
    /// </summary>
    Task<(IReadOnlyList<CourseQuestionMessage> Messages, bool HasEarlier)> GetMessagesAsync(
        Guid questionId,
        CourseQuestionMessage? before,
        int limit,
        CancellationToken cancellationToken = default);

    /// <summary>Removes the question; its messages go with it.</summary>
    void Remove(CourseQuestion question);
}
