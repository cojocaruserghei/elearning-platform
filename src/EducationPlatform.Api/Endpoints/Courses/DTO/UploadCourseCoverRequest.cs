namespace EducationPlatform.Api.Endpoints.Courses.DTO;

/// <summary>
/// The <c>multipart/form-data</c> body of <c>PUT /api/courses/{id}/cover</c>: the picture and the 16:9 area
/// to cut from it, in pixels of the upright picture (019 contracts/course-cover-api.md).
/// </summary>
public sealed class UploadCourseCoverRequest
{
    public Guid Id { get; set; }

    public IFormFile? File { get; set; }

    public int CropX { get; set; }

    public int CropY { get; set; }

    public int CropWidth { get; set; }

    public int CropHeight { get; set; }
}
