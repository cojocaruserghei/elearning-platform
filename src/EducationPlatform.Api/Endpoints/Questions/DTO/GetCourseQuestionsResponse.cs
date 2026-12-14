namespace EducationPlatform.Api.Endpoints.Questions.DTO;

/// <summary><paramref name="WaitingCount"/> is null for a student.</summary>
public sealed record GetCourseQuestionsResponse(
    IReadOnlyList<QuestionResponse> Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    int TotalPages,
    int? WaitingCount);
