using EducationPlatform.Application.Courses.Questions.Models;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.ResolveQuestion;

public sealed record ResolveQuestionResult(bool Succeeded, ResolveQuestionError? Error, QuestionListItem? Question)
{
    public static ResolveQuestionResult Success(QuestionListItem question) => new(true, null, question);

    public static ResolveQuestionResult Failure(ResolveQuestionError error) => new(false, error, null);
}
