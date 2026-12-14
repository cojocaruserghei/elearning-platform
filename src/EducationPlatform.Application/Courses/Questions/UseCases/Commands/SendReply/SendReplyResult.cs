using EducationPlatform.Application.Courses.Questions.Models;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.SendReply;

public sealed record SendReplyResult(
    bool Succeeded,
    SendReplyError? Error,
    QuestionListItem? Question,
    QuestionMessageItem? Message)
{
    public static SendReplyResult Success(QuestionListItem question, QuestionMessageItem message) =>
        new(true, null, question, message);

    public static SendReplyResult Failure(SendReplyError error) => new(false, error, null, null);
}
