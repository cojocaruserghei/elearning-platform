namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.AskQuestion;

public enum AskQuestionError
{
    NotFound,

    /// <summary>A Published course, which anyone signed in can see, and no Active enrollment.</summary>
    NotEnrolled,

    CourseNotPublished,

    InvalidSource,

    InvalidSourceTime,

    TooManyWaiting
}
