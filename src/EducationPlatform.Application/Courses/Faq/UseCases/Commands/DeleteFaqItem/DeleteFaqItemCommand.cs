using MediatR;

namespace EducationPlatform.Application.Courses.Faq.UseCases.Commands.DeleteFaqItem;

public sealed record DeleteFaqItemCommand(Guid CourseId, Guid ItemId) : IRequest<DeleteFaqItemResult>;
