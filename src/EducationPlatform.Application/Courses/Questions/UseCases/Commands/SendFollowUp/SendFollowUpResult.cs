using EducationPlatform.Application.Courses.Questions.Models;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.SendFollowUp;

public sealed record SendFollowUpResult(
    bool Succeeded,
    SendFollowUpError? Error,
    QuestionListItem? Question,
    QuestionMessageItem? Message)
{
    public static SendFollowUpResult Success(QuestionListItem question, QuestionMessageItem message) =>
        new(true, null, question, message);

    public static SendFollowUpResult Failure(SendFollowUpError error) => new(false, error, null, null);
}
