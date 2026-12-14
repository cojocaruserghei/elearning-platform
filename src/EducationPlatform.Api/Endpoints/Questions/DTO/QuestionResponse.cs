using EducationPlatform.Application.Courses.Questions.Models;

namespace EducationPlatform.Api.Endpoints.Questions.DTO;

/// <summary>029 contracts/questions-api.md "Question". <paramref name="Student"/> is null for the student.</summary>
public sealed record QuestionResponse(
    Guid Id,
    string Status,
    string Text,
    DateTimeOffset CreatedAt,
    DateTimeOffset LastMessageAt,
    Guid LastMessageId,
    int MessageCount,
    bool HasReply,
    QuestionSourceResponse? Source,
    QuestionStudentResponse? Student)
{
    public static QuestionResponse From(QuestionListItem item)
    {
        var question = item.Question;
        return new QuestionResponse(
            question.Id,
            question.Status.ToString(),
            item.Text,
            question.CreatedAt,
            question.LastMessageAt,
            question.LastMessageId,
            question.MessageCount,
            question.HasReply,
            QuestionSourceResponse.From(question.Source, item.SourceAvailable),
            QuestionStudentResponse.From(item.Student));
    }
}
