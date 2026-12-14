namespace EducationPlatform.Api.Endpoints.Questions.DTO;

public sealed class AskQuestionRequest
{
    public string? Text { get; set; }

    public AskQuestionSourceRequest? Source { get; set; }
}

public sealed class AskQuestionSourceRequest
{
    /// <summary><c>Recording</c>, <c>Document</c>, <c>Faq</c> or <c>ChatMessage</c>.</summary>
    public string? Kind { get; set; }

    /// <summary>The recording, material, FAQ entry or chat message.</summary>
    public Guid ItemId { get; set; }

    /// <summary>A moment in a recording.</summary>
    public int? TimeSeconds { get; set; }
}
