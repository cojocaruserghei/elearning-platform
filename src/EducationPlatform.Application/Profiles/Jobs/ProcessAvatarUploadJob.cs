using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.Application.Profiles.Jobs;

/// <summary>Scans, resizes and publishes one avatar upload (014 research R3). IDs only.</summary>
public sealed record ProcessAvatarUploadJob(Guid UserId, Guid UploadId) : IJob;
