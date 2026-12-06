namespace EducationPlatform.Api.Endpoints.Faq.DTO;

/// <summary>The body of <c>POST …/faq</c> and <c>PUT …/faq/{itemId}</c>.</summary>
public sealed class FaqItemRequest
{
    public string? Question { get; init; }

    public string? Answer { get; init; }
}
