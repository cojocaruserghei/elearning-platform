namespace EducationPlatform.Application.Courses.Questions.UseCases.Queries.GetQuestionMessages;

public enum GetQuestionMessagesError
{
    NotFound,

    /// <summary><c>before</c> isn't a message of this question.</summary>
    InvalidBefore
}
