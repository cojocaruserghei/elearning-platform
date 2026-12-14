namespace EducationPlatform.Api.Endpoints.Questions.DTO;

/// <summary>The new message and the question after it.</summary>
public sealed record QuestionMessageSentResponse(QuestionResponse Question, QuestionMessageResponse Message);
