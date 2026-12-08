namespace EducationPlatform.Application.Courses.Models;

/// <summary>A course cover upload still Scanning (019 research R1).</summary>
public sealed record PendingCoverUpload(Guid CourseId, Guid UploadId);
