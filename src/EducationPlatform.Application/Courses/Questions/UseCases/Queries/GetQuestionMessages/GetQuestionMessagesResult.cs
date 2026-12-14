using EducationPlatform.Application.Courses.Questions.Models;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Queries.GetQuestionMessages;

public sealed record GetQuestionMessagesResult(
    bool Succeeded,
    GetQuestionMessagesError? Error,
    QuestionConversation? Conversation)
{
    public static GetQuestionMessagesResult Success(QuestionConversation conversation) =>
        new(true, null, conversation);

    public static GetQuestionMessagesResult Failure(GetQuestionMessagesError error) => new(false, error, null);
}
