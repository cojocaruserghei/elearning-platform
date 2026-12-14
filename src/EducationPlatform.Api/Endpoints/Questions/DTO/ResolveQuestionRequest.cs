namespace EducationPlatform.Api.Endpoints.Questions.DTO;

public sealed class ResolveQuestionRequest
{
    /// <summary>The newest message the person has on screen.</summary>
    public Guid LastMessageId { get; set; }
}
