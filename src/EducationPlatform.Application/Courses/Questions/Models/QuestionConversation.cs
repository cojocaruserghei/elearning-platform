namespace EducationPlatform.Application.Courses.Questions.Models;

/// <summary>One part of a conversation, oldest message first (029 data-model.md "Read models").</summary>
public sealed record QuestionConversation(
    QuestionListItem Question,
    IReadOnlyList<QuestionMessageItem> Messages,
    bool HasEarlier);
