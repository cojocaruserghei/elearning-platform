using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Courses.Materials.UseCases.Commands.UploadCourseMaterial;

/// <summary>The course's quota at the time of a <c>QuotaExceeded</c> refusal, in bytes.</summary>
public sealed record MaterialQuota(long QuotaBytes, long UsedBytes)
{
    public long RemainingBytes => Math.Max(0, QuotaBytes - UsedBytes);
}

public sealed record UploadCourseMaterialResult(
    bool Succeeded,
    UploadCourseMaterialError? Error,
    CourseMaterial? Material,
    MaterialQuota? Quota)
{
    public static UploadCourseMaterialResult Success(CourseMaterial material) => new(true, null, material, null);

    public static UploadCourseMaterialResult Failure(UploadCourseMaterialError error) => new(false, error, null, null);

    public static UploadCourseMaterialResult QuotaExceeded(MaterialQuota quota) =>
        new(false, UploadCourseMaterialError.QuotaExceeded, null, quota);
}
