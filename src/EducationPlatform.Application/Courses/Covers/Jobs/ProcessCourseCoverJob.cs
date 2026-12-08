using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.Application.Courses.Covers.Jobs;

/// <summary>Scans, crops and publishes one course cover upload (019 research R1). IDs only.</summary>
public sealed record ProcessCourseCoverJob(Guid CourseId, Guid UploadId) : IJob;
