namespace EducationPlatform.Domain.Enums;

/// <summary>
/// The state of a course invitation (spec 008 BR-001). The numbers are stored: never renumber. Every
/// state except <see cref="Pending"/> is final.
/// </summary>
public enum InvitationStatus
{
    Pending = 1,
    Accepted = 2,
    Declined = 3,
    Revoked = 4,
    Expired = 5
}
