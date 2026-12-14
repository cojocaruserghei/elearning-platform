using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.Questions.UseCases.Queries.GetCourseQuestions;

public sealed record GetCourseQuestionsQuery(Guid CourseId, QuestionStatus? Status, int PageNumber, int PageSize)
    : IRequest<GetCourseQuestionsResult>;
