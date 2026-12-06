using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Api.Endpoints.Faq.DTO;

/// <summary>An FAQ entry (contracts/faq-api.md). The answer is Markdown, rendered by the client.</summary>
public sealed record FaqItemResponse(Guid Id, string Question, string Answer, int SortOrder, DateTimeOffset UpdatedAt)
{
    public static FaqItemResponse From(CourseFaqItem item) =>
        new(item.Id, item.Question, item.Answer, item.SortOrder, item.UpdatedAt);
}
