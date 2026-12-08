using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.Application.Identity.Interfaces;

/// <summary>
/// The user accounts of ASP.NET Identity (005). The rules that must hold atomically with the write,
/// such as "there is always an active administrator" (FR-009), are checked inside the store's
/// transaction.
/// </summary>
public interface IIdentityService
{
    /// <summary>
    /// Creates an active account in the Student role (FR-001). Returns <c>null</c> when the email is
    /// already registered.
    /// </summary>
    Task<Guid?> CreateStudentAsync(
        string email,
        string password,
        string displayName,
        string? preferredLanguage,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks a login (FR-003). Returns the user's ID only for an active, unlocked user with the right
    /// password. A wrong password counts toward the lockout. Unknown users cost the same password
    /// hashing as known ones (Gap 7).
    /// </summary>
    Task<Guid?> CheckPasswordAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default);

    Task<UserAccount?> FindByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<UserListPage> ListAsync(
        UserListFilter filter,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Replaces the user's roles and updates their security stamp when anything changed (FR-006).
    /// </summary>
    Task<RoleChangeOutcome> SetRolesAsync(
        Guid userId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Activates or deactivates the user and updates their security stamp when it changed (FR-006).
    /// </summary>
    Task<StatusChangeOutcome> SetActiveAsync(
        Guid userId,
        bool isActive,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The accounts with these emails (trimmed and lowercase), in one query (008 research R6 step 3).
    /// </summary>
    Task<IReadOnlyList<AccountMatch>> FindByEmailsAsync(
        IReadOnlyCollection<string> normalizedEmails,
        CancellationToken cancellationToken = default);

    /// <summary>The accounts with these IDs, in one query (008 research R6 step 4).</summary>
    Task<IReadOnlyList<AccountMatch>> FindByIdsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Active users in the Student role whose display name contains <paramref name="search"/> (ignoring
    /// case) or whose email equals it exactly, ordered by display name then ID (008 FR-014, research R9).
    /// </summary>
    Task<(IReadOnlyList<StudentOption> Items, int TotalCount)> SearchStudentsAsync(
        string search,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>Ends a lockout and resets the failed-login count. Returns false for an unknown user.</summary>
    Task<bool> UnlockAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes the password after checking the current one, and updates the security stamp (014 research
    /// R7). A wrong current password doesn't count toward the lockout.
    /// </summary>
    Task<PasswordChangeOutcome> ChangePasswordAsync(
        Guid userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default);

    /// <summary>The account connected to this external login, or null (023 FR-006).</summary>
    Task<ExternalAccount?> FindByLoginAsync(
        string provider,
        string providerKey,
        CancellationToken cancellationToken = default);

    /// <summary>The account with this e-mail address (compared as Identity normalizes it), or null (023 FR-004).</summary>
    Task<ExternalAccount?> FindByEmailAsync(
        string email,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates an active Student with no password, a confirmed e-mail address and this external login,
    /// in one transaction (023 FR-002, BR-001, BR-003). Returns <c>null</c> when the e-mail address or
    /// the login is already taken.
    /// </summary>
    Task<Guid?> CreateStudentWithLoginAsync(
        string email,
        string displayName,
        string preferredLanguage,
        string provider,
        string providerKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Connects the external login to the account (023 FR-004). Anything else the caller added to the
    /// unit of work, such as a queued e-mail, is stored by the same save; on a duplicate none of it is.
    /// </summary>
    Task<ExternalLoginOutcome> AddLoginAsync(
        Guid userId,
        string provider,
        string providerKey,
        CancellationToken cancellationToken = default);

    /// <summary>Whether the account already has a login from this provider (023 BR-004).</summary>
    Task<bool> HasLoginAsync(
        Guid userId,
        string provider,
        CancellationToken cancellationToken = default);
}
