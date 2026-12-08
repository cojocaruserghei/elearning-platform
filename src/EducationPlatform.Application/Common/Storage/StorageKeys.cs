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

    /// <summary>The uploaded original of a course cover, waiting for its scan (019 data-model.md).</summary>
    public static string CourseCoverOriginal(Guid courseId, Guid uploadId) =>
        $"{CourseCoverPrefix(courseId, uploadId)}original";

    /// <summary>One processed size of a course cover: <c>card.webp</c> or <c>banner.webp</c>.</summary>
    public static string CourseCover(Guid courseId, Guid coverId, CourseCoverSize size) =>
        $"{CourseCoverPrefix(courseId, coverId)}{(size == CourseCoverSize.Banner ? "banner" : "card")}.webp";

    /// <summary>Every cover file of a course. Ends with '/'.</summary>
    public static string CourseCoversPrefix(Guid courseId)
    {
        if (courseId == Guid.Empty)
        {
            throw new ArgumentException("A course ID is required.", nameof(courseId));
        }

        return $"courses/{courseId:D}/covers/";
    }

    /// <summary>The files of one cover upload. Ends with '/', so a prefix delete never reaches another.</summary>
    public static string CourseCoverPrefix(Guid courseId, Guid coverId)
    {
        if (coverId == Guid.Empty)
        {
            throw new ArgumentException("A cover ID is required.", nameof(coverId));
        }

        return $"{CourseCoversPrefix(courseId)}{coverId:D}/";
    }

    private static string AvatarFolder(Guid userId, Guid uploadId)
    {
        if (userId == Guid.Empty || uploadId == Guid.Empty)
        {
            throw new ArgumentException("A user and an upload ID are required.");
        }

        return $"users/{userId:D}/avatars/{uploadId:D}";
    }
}

/// <summary>The two stored sizes of a course cover (019 data-model.md).</summary>
public enum CourseCoverSize
{
    Card,
    Banner
}
