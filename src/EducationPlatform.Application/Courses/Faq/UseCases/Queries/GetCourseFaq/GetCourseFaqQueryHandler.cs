using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Services;
using MediatR;

namespace EducationPlatform.Application.Courses.Faq.UseCases.Queries.GetCourseFaq;

/// <summary>The FAQ for readers, by <c>SortOrder</c> then creation time (spec 012 US4).</summary>
public sealed class GetCourseFaqQueryHandler(
    CourseContentAccess contentAccess,
    ICourseFaqRepository faq) : IRequestHandler<GetCourseFaqQuery, GetCourseFaqResult>
{
    public async Task<GetCourseFaqResult> Handle(GetCourseFaqQuery request, CancellationToken cancellationToken)
    {
        var access = await contentAccess.ForReadAsync(request.CourseId, cancellationToken);
        if (!access.Succeeded)
        {
            return GetCourseFaqResult.Failure(GetCourseFaqError.NotFound);
        }

        return GetCourseFaqResult.Success(await faq.ListAsync(request.CourseId, cancellationToken));
    }
}
