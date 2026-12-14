namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.DeleteQuestion;

public sealed record DeleteQuestionResult(bool Succeeded, DeleteQuestionError? Error)
{
    public static DeleteQuestionResult Success() => new(true, null);

    public static DeleteQuestionResult Failure(DeleteQuestionError error) => new(false, error);
}
