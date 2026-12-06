namespace EducationPlatform.Application.Identity.DTO;

public enum PasswordChangeStatus
{
    Changed,
    WrongPassword,

    /// <summary>An Identity password validator refused the new password; see <see cref="PasswordChangeOutcome.Errors"/>.</summary>
    Rejected,
    NotFound
}

/// <summary>The result of <c>IIdentityService.ChangePasswordAsync</c> (014 research R7).</summary>
public sealed record PasswordChangeOutcome(PasswordChangeStatus Status, IReadOnlyList<string> Errors)
{
    public static PasswordChangeOutcome Of(PasswordChangeStatus status) => new(status, []);
}
