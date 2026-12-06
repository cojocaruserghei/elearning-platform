using MediatR;

namespace EducationPlatform.Application.Courses.Faq.UseCases.Commands.ReorderFaqItems;

/// <summary>Every entry ID of the course, in the new order.</summary>
public sealed record ReorderFaqItemsCommand(Guid CourseId, IReadOnlyList<Guid> ItemIds) : IRequest<ReorderFaqItemsResult>;
