namespace EducationPlatform.Api.Endpoints.Questions.DTO;

public sealed record GetQuestionMessagesResponse(
    QuestionResponse Question,
    IReadOnlyList<QuestionMessageResponse> Messages,
    bool HasEarlier);
