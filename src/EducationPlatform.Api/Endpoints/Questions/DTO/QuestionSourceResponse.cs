using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Api.Endpoints.Questions.DTO;

/// <summary><paramref name="Available"/> is false once the item is gone.</summary>
public sealed record QuestionSourceResponse(
    string Kind,
    Guid ItemId,
    string Title,
    int? TimeSeconds,
    Guid? ClassroomId,
    string? SenderName,
    string? Excerpt,
    bool Available)
{
    public static QuestionSourceResponse? From(QuestionSource? source, bool available) =>
        source is null
            ? null
            : new QuestionSourceResponse(
                source.Kind.ToString(),
                source.ItemId,
                source.Title,
                source.TimeSeconds,
                source.ClassroomId,
                source.SenderName,
                source.Excerpt,
                available);
}
