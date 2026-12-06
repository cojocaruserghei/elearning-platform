using MediatR;

namespace EducationPlatform.Application.Courses.Faq.UseCases.Commands.UpdateFaqItem;

public sealed record UpdateFaqItemCommand(Guid CourseId, Guid ItemId, string Question, string Answer)
    : IRequest<UpdateFaqItemResult>;
