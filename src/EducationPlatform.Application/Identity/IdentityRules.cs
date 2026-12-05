namespace EducationPlatform.Application.Identity;

/// <summary>The account rules shared by the identity use cases and the identity store (005).</summary>
public static class IdentityRules
{
    public const string AdminRole = "Admin";
    public const string TeacherRole = "Teacher";
    public const string StudentRole = "Student";

    /// <summary>The three fixed role names (005 FR-010), in their stored spelling.</summary>
    public static readonly IReadOnlyList<string> Roles = [AdminRole, TeacherRole, StudentRole];

    /// <summary>Same limit as ASP.NET Identity's email column.</summary>
    public const int MaxEmailLength = 256;

    /// <summary>
    /// 005 FR-002. ASP.NET Identity enforces the same rules; the validators check them first so
    /// the caller gets field errors.
    /// </summary>
    public const int MinPasswordLength = 12;

    /// <summary>
    /// 005 Gap 14: the live classroom copies the display name into a 256-character column
    /// (<c>ClassroomMessages.SenderDisplayName</c>).
    /// </summary>
    public const int MaxDisplayNameLength = 256;

    public const int MaxSearchLength = 256;

    public const int MaxPageSize = 100;
}
