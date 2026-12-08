using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.Application.Courses.Materials.Jobs;

/// <summary>
/// Deletes every stored object under one folder (019 research R9), for example a replaced course cover.
/// The prefix only; it must end with '/'.
/// </summary>
public sealed record DeleteStoredFolderJob(string Prefix) : IJob;
