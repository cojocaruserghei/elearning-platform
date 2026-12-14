namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.ResolveQuestion;

public enum ResolveQuestionError
{
    NotFound,
    CourseArchived,

    /// <summary>Only for the teacher; a student without an enrollment gets <see cref="NotFound"/>.</summary>
    StudentNotEnrolled,

    /// <summary>There is a message the person hasn't seen (FR-013).</summary>
    NewMessage
}
