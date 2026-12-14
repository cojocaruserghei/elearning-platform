using EducationPlatform.Application.Courses.Questions.Models;
using MediatR;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Commands.AskQuestion;

public sealed record AskQuestionCommand(Guid CourseId, string Text, QuestionSourceChoice? Source = null)
    : IRequest<AskQuestionResult>;
