namespace EducationPlatform.Application.Courses.Faq.UseCases.Commands.AddFaqItem;

public enum AddFaqItemError
{
    NotFound,
    Forbidden,
    CourseArchived,
    FaqLimitReached
}
