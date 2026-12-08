namespace EducationPlatform.Domain.Enums;

/// <summary>The state of a course's latest cover upload (019 data-model.md). Null on the course means none.</summary>
public enum CourseCoverUploadStatus
{
    /// <summary>The upload waits for its scan and processing.</summary>
    Scanning = 1,

    /// <summary>The last upload failed a check; it stays until the next upload or remove.</summary>
    Rejected = 2
}
