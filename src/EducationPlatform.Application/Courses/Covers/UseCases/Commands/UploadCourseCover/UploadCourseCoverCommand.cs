using MediatR;

namespace EducationPlatform.Application.Courses.Covers.UseCases.Commands.UploadCourseCover;

/// <summary>
/// One cover picture and the 16:9 area to cut from it (019 contracts/course-cover-api.md).
/// <paramref name="Content"/> must be seekable.
/// </summary>
public sealed record UploadCourseCoverCommand(
    Guid CourseId,
    Stream Content,
    long Length,
    int CropX,
    int CropY,
    int CropWidth,
    int CropHeight) : IRequest<UploadCourseCoverResult>;
