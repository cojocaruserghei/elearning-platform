namespace EducationPlatform.Domain.Enums;

/// <summary>The state of a user's latest avatar upload (spec 014 FR-001, data-model.md).</summary>
public enum AvatarScanStatus
{
    /// <summary>An upload waits for its scan and resize; the old avatar (or initials) is shown.</summary>
    Pending = 1,

    /// <summary>The latest upload is the current avatar.</summary>
    Clean = 2,

    /// <summary>The latest upload was infected or not a readable image; the old avatar stays.</summary>
    Rejected = 3
}
