using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Api.Endpoints.Materials.DTO;

/// <summary>
/// One material (contracts/materials-api.md). <c>scanStatus</c> is the enum's name; the uploader is not
/// returned (privacy).
/// </summary>
public sealed record MaterialResponse(
    Guid Id,
    string? Title,
    string? Description,
    string FileName,
    string ContentType,
    long SizeBytes,
    string ScanStatus,
    DateTimeOffset UploadedAt)
{
    public static MaterialResponse From(CourseMaterial material) =>
        new(
            material.Id,
            material.Title,
            material.Description,
            material.FileName,
            material.ContentType,
            material.SizeBytes,
            material.ScanStatus.ToString(),
            material.UploadedAt);
}
