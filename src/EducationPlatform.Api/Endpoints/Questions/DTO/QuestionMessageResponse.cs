using EducationPlatform.Application.Courses.Questions.Models;

namespace EducationPlatform.Api.Endpoints.Questions.DTO;

/// <summary>029 contracts/questions-api.md "Message".</summary>
public sealed record QuestionMessageResponse(
    Guid Id,
    bool IsReply,
    bool IsMine,
    string? AuthorName,
    string Text,
    DateTimeOffset SentAt,
    DateTimeOffset? EditedAt)
{
    public static QuestionMessageResponse From(QuestionMessageItem item) =>
        new(
            item.Message.Id,
            item.Message.IsReply,
            item.IsMine,
            item.AuthorName,
            item.Message.Text,
            item.Message.SentAt,
            item.Message.EditedAt);
}
