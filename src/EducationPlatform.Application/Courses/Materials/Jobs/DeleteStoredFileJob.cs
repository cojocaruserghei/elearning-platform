using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.Application.Courses.Materials.Jobs;

/// <summary>Deletes one object from file storage (research R6, R10). The key only.</summary>
public sealed record DeleteStoredFileJob(string StorageKey) : IJob;
