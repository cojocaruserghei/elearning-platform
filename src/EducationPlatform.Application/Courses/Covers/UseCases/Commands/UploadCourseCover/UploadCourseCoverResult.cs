using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Courses.Covers.UseCases.Commands.UploadCourseCover;

public sealed record UploadCourseCoverResult(
    bool Succeeded,
    CourseCoverUploadStatus? CoverUploadStatus,
    UploadCourseCoverError? Error)
{
    public static UploadCourseCoverResult Success() => new(true, CourseCoverUploadStatus.Scanning, null);

    public static UploadCourseCoverResult Failure(UploadCourseCoverError error) => new(false, null, error);
}
