using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Services;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.Materials.UseCases.Queries.GetMaterialDownload;

/// <summary>
/// A 5-minute signed URL for a Clean material, downloading as an attachment with its safe file name and
/// stored content type (research R9). Students never learn that a non-Clean material exists (404); staff
/// get <c>NotAvailable</c>. The URL is never logged.
/// </summary>
public sealed class GetMaterialDownloadQueryHandler(
    CourseContentAccess contentAccess,
    ICourseMaterialRepository materials,
    IFileStorage storage) : IRequestHandler<GetMaterialDownloadQuery, GetMaterialDownloadResult>
{
    public async Task<GetMaterialDownloadResult> Handle(GetMaterialDownloadQuery request, CancellationToken cancellationToken)
    {
        var access = await contentAccess.ForReadAsync(request.CourseId, cancellationToken);
        if (!access.Succeeded)
        {
            return GetMaterialDownloadResult.Failure(GetMaterialDownloadError.NotFound);
        }

        var material = await materials.GetByIdAsync(request.CourseId, request.MaterialId, cancellationToken);
        if (material is null)
        {
            return GetMaterialDownloadResult.Failure(GetMaterialDownloadError.NotFound);
        }

        if (material.ScanStatus != ScanStatus.Clean)
        {
            return GetMaterialDownloadResult.Failure(access.IsStaff
                ? GetMaterialDownloadError.NotAvailable
                : GetMaterialDownloadError.NotFound);
        }

        var link = storage.GetReadUrl(
            material.StorageKey,
            material.FileName,
            material.ContentType,
            MaterialOptions.DownloadLifetime);

        return GetMaterialDownloadResult.Success(link);
    }
}
