namespace EducationPlatform.Api.Endpoints.Materials.DTO;

/// <summary>The <c>multipart/form-data</c> parts of an upload: one file, an optional title and description.</summary>
public sealed class UploadCourseMaterialRequest
{
    public IFormFile? File { get; set; }

    public string? Title { get; set; }

    public string? Description { get; set; }
}
