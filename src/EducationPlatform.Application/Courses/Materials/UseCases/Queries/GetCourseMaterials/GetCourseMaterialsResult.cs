using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Courses.Materials.UseCases.Queries.GetCourseMaterials;

/// <summary>The course's storage use, in bytes. Staff only.</summary>
public sealed record MaterialUsage(long UsedBytes, long QuotaBytes);

public sealed record GetCourseMaterialsResult(
    bool Succeeded,
    GetCourseMaterialsError? Error,
    IReadOnlyList<CourseMaterial> Materials,
    MaterialUsage? Usage)
{
    public static GetCourseMaterialsResult Success(IReadOnlyList<CourseMaterial> materials, MaterialUsage? usage) =>
        new(true, null, materials, usage);

    public static GetCourseMaterialsResult Failure(GetCourseMaterialsError error) => new(false, error, [], null);
}
