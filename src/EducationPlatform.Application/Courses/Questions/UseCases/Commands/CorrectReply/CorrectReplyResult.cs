using EducationPlatform.Application.Courses.Questions.Models;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.CorrectReply;

public sealed record CorrectReplyResult(bool Succeeded, CorrectReplyError? Error, QuestionMessageItem? Message)
{
    public static CorrectReplyResult Success(QuestionMessageItem message) => new(true, null, message);

    public static CorrectReplyResult Failure(CorrectReplyError error) => new(false, error, null);
}
