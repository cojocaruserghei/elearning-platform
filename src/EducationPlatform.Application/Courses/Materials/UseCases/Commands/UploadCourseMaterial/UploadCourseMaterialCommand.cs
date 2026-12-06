using MediatR;

namespace EducationPlatform.Application.Courses.Materials.UseCases.Commands.UploadCourseMaterial;

/// <summary>
/// One uploaded file (spec 012 US1, contracts/materials-api.md). <paramref name="Content"/> must be
/// seekable; the endpoint passes the buffered form file.
/// </summary>
public sealed record UploadCourseMaterialCommand(
    Guid CourseId,
    Stream Content,
    string FileName,
    long Length,
    string? Title,
    string? Description) : IRequest<UploadCourseMaterialResult>;
