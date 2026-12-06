using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Services;
using MediatR;

namespace EducationPlatform.Application.Courses.Materials.UseCases.Queries.GetCourseMaterials;

/// <summary>
/// The material list (spec 012 US2, contracts/materials-api.md), newest first. Students get Clean
/// materials only and no usage (fail-closed, research R6); staff get every status and the usage.
/// </summary>
public sealed class GetCourseMaterialsQueryHandler(
    CourseContentAccess contentAccess,
    ICourseMaterialRepository materials,
    MaterialOptions options) : IRequestHandler<GetCourseMaterialsQuery, GetCourseMaterialsResult>
{
    public async Task<GetCourseMaterialsResult> Handle(GetCourseMaterialsQuery request, CancellationToken cancellationToken)
    {
        var access = await contentAccess.ForReadAsync(request.CourseId, cancellationToken);
        if (!access.Succeeded)
        {
            return GetCourseMaterialsResult.Failure(GetCourseMaterialsError.NotFound);
        }

        var list = await materials.ListAsync(request.CourseId, cleanOnly: !access.IsStaff, cancellationToken);
        if (!access.IsStaff)
        {
            return GetCourseMaterialsResult.Success(list, null);
        }

        var used = await materials.GetUsageBytesAsync(request.CourseId, cancellationToken);
        return GetCourseMaterialsResult.Success(list, new MaterialUsage(used, options.QuotaBytes));
    }
}
