using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.Application.Courses.Materials.Jobs;

/// <summary>Scans one stored material with ClamAV (spec 012 FR-005, research R6). IDs only.</summary>
public sealed record ScanCourseMaterialJob(Guid MaterialId) : IJob;
