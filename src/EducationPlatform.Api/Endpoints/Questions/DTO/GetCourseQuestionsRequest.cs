namespace EducationPlatform.Api.Endpoints.Questions.DTO;

public sealed class GetCourseQuestionsRequest
{
    /// <summary>"Waiting", "Answered" or "Resolved", case ignored; missing means all.</summary>
    public string? Status { get; set; }

    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}
