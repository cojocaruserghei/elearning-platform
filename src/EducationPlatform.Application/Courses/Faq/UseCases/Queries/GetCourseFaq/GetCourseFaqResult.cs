using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Courses.Faq.UseCases.Queries.GetCourseFaq;

public sealed record GetCourseFaqResult(bool Succeeded, GetCourseFaqError? Error, IReadOnlyList<CourseFaqItem> Items)
{
    public static GetCourseFaqResult Success(IReadOnlyList<CourseFaqItem> items) => new(true, null, items);

    public static GetCourseFaqResult Failure(GetCourseFaqError error) => new(false, error, []);
}
