namespace EducationPlatform.Domain.Enums;

/// <summary>What a question can point to (029 data-model.md "QuestionSource"). Stored as int.</summary>
public enum QuestionSourceKind
{
    Recording = 1,
    Document = 2,
    Faq = 3,
    ChatMessage = 4
}
