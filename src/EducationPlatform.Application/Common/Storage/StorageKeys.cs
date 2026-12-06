namespace EducationPlatform.Application.Common.Storage;

/// <summary>Server-generated storage keys (spec 012 FR-002). Never built from a file name.</summary>
public static class StorageKeys
{
    public static string CourseMaterial(Guid courseId, Guid materialId) =>
        $"courses/{courseId:D}/materials/{materialId:D}";

    /// <summary>
    /// The folder egress writes one recording's HLS files into (spec 013 FR-003, research R5). Ends with
    /// '/', so a prefix delete never reaches another recording.
    /// </summary>
    public static string RecordingPrefix(Guid courseId, Guid sessionId, Guid recordingId) =>
        $"recordings/{courseId:D}/{sessionId:D}/{recordingId:D}/";

    /// <summary>The uploaded original of an avatar, waiting for its scan (spec 014 research R2).</summary>
    public static string AvatarOriginal(Guid userId, Guid uploadId) =>
        $"{AvatarFolder(userId, uploadId)}/original";

    /// <summary>The scanned, resized 256x256 WebP avatar (spec 014 research R3).</summary>
    public static string Avatar(Guid userId, Guid uploadId) =>
        $"{AvatarFolder(userId, uploadId)}.webp";

    private static string AvatarFolder(Guid userId, Guid uploadId)
    {
        if (userId == Guid.Empty || uploadId == Guid.Empty)
        {
            throw new ArgumentException("A user and an upload ID are required.");
        }

        return $"users/{userId:D}/avatars/{uploadId:D}";
    }
}
