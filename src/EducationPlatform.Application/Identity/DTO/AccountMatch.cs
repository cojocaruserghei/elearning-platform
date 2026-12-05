namespace EducationPlatform.Application.Identity.DTO;

/// <summary>
/// An account found by ID or email when sending invitations (008 research R6 steps 3–4).
/// <see cref="Email"/> is trimmed and lowercase. Never returned to a client.
/// </summary>
public sealed record AccountMatch(
    Guid Id,
    string Email,
    string DisplayName,
    bool IsActive,
    bool IsStudent)
{
    public bool IsActiveStudent => IsActive && IsStudent;
}
