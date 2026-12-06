using MediatR;

namespace EducationPlatform.Application.Courses.Faq.UseCases.Queries.GetCourseFaq;

public sealed record GetCourseFaqQuery(Guid CourseId) : IRequest<GetCourseFaqResult>;
