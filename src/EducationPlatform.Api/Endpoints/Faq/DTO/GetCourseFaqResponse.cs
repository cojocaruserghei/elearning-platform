namespace EducationPlatform.Api.Endpoints.Faq.DTO;

public sealed record GetCourseFaqResponse(IReadOnlyList<FaqItemResponse> Items);
