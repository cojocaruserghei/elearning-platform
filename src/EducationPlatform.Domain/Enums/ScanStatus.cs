namespace EducationPlatform.Domain.Enums;

/// <summary>The virus scan state of a course material (spec 012 FR-005).</summary>
public enum ScanStatus
{
    /// <summary>Stored, not scanned yet. Hidden from students; counts toward the quota.</summary>
    Pending = 1,

    /// <summary>Scanned, no threat found. Visible to readers; counts toward the quota.</summary>
    Clean = 2,

    /// <summary>A threat was found and the file was deleted. The row stays for history.</summary>
    Infected = 3
}
