using MediatR;

namespace EducationPlatform.Application.Courses.Faq.UseCases.Commands.AddFaqItem;

public sealed record AddFaqItemCommand(Guid CourseId, string Question, string Answer) : IRequest<AddFaqItemResult>;
