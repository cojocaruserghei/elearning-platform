namespace EducationPlatform.Api.Endpoints.Questions.DTO;

public sealed class GetQuestionMessagesRequest
{
    /// <summary>A message of the question; the answer holds the ones before it.</summary>
    public Guid? Before { get; set; }
}
