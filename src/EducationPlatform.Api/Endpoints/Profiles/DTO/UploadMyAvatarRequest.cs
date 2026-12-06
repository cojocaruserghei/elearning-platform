namespace EducationPlatform.Api.Endpoints.Profiles.DTO;

/// <summary>The <c>multipart/form-data</c> body of <c>PUT /api/me/avatar</c>: one part <c>file</c>.</summary>
public sealed class UploadMyAvatarRequest
{
    public IFormFile? File { get; set; }
}
