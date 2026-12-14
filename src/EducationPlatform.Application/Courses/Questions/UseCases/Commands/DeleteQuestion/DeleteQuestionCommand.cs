using MediatR;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.DeleteQuestion;

public sealed record DeleteQuestionCommand(Guid CourseId, Guid QuestionId) : IRequest<DeleteQuestionResult>;
