using EducationPlatform.Application.Courses.Questions.Models;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.AskQuestion;

public sealed record AskQuestionResult(bool Succeeded, AskQuestionError? Error, QuestionListItem? Question)
{
    public static AskQuestionResult Success(QuestionListItem question) => new(true, null, question);

    public static AskQuestionResult Failure(AskQuestionError error) => new(false, error, null);
}
