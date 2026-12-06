using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.Application.Recordings.Jobs.DeleteRecordingFiles;

/// <summary>Deletes a deleted recording's files (research R12). Carries the prefix, never user input.</summary>
public sealed record DeleteRecordingFilesJob(string StorageKeyPrefix) : IJob;
