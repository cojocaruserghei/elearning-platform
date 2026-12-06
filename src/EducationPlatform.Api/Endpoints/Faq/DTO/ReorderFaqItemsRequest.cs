namespace EducationPlatform.Api.Endpoints.Faq.DTO;

/// <summary>Every entry ID of the course, in the new order.</summary>
public sealed class ReorderFaqItemsRequest
{
    public IReadOnlyList<Guid>? ItemIds { get; init; }
}
