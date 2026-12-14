using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Notifications.Interfaces;

/// <summary>
/// Tells the other side of a question about a new message (029 FR-026, FR-027). Both methods add the
/// notification to the current unit of work; the caller saves it with the message.
/// </summary>
public interface IQuestionNotifier
{
    /// <summary>
    /// A new question or a follow-up, for the course's current teacher. <paramref name="studentName"/> is the
    /// student's display name, or empty: never an email address or user name.
    /// </summary>
    Task StudentWroteAsync(
        Course course,
        CourseQuestion question,
        string? studentName,
        bool isFollowUp,
        CancellationToken cancellationToken);

    /// <summary>A reply, for the student who asked.</summary>
    Task TeacherRepliedAsync(Course course, CourseQuestion question, CancellationToken cancellationToken);
}
