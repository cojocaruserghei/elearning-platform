using EducationPlatform.Application.Common.Interfaces;

namespace EducationPlatform.Application.Courses.Materials.UseCases.Queries.GetMaterialDownload;

public sealed record GetMaterialDownloadResult(bool Succeeded, GetMaterialDownloadError? Error, SignedUrl? Link)
{
    public static GetMaterialDownloadResult Success(SignedUrl link) => new(true, null, link);

    public static GetMaterialDownloadResult Failure(GetMaterialDownloadError error) => new(false, error, null);
}
