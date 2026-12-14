using MediatR;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Queries.GetQuestionMessages;

/// <summary><paramref name="Before"/>: a message of the question; null for the newest ones.</summary>
public sealed record GetQuestionMessagesQuery(Guid CourseId, Guid QuestionId, Guid? Before)
    : IRequest<GetQuestionMessagesResult>;
