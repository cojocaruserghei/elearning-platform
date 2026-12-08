using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.IntegrationTests.CourseInvitations;

/// <summary>
/// The account lookup the enroll handler needs (<see cref="IIdentityService.FindByIdAsync"/>), read
/// straight from the users table. Every other member is unused by these tests.
/// </summary>
public sealed class DbAccountLookup(EducationPlatformDbContext context) : IIdentityService
{
    public async Task<UserAccount?> FindByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await context.Users.AsNoTracking().SingleOrDefaultAsync(row => row.Id == userId, cancellationToken);

        return user is null
            ? null
            : new UserAccount(user.Id, user.Email ?? string.Empty, user.UserName ?? string.Empty, user.DisplayName,
                user.EmailConfirmed, user.IsActive, user.LockoutEnd, []);
    }

    public Task<Guid?> CreateStudentAsync(string email, string password, string displayName, string? preferredLanguage, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<Guid?> CheckPasswordAsync(string email, string password, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<UserListPage> ListAsync(UserListFilter filter, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<RoleChangeOutcome> SetRolesAsync(Guid userId, IReadOnlyCollection<string> roles, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<StatusChangeOutcome> SetActiveAsync(Guid userId, bool isActive, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<IReadOnlyList<AccountMatch>> FindByEmailsAsync(IReadOnlyCollection<string> normalizedEmails, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<IReadOnlyList<AccountMatch>> FindByIdsAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<(IReadOnlyList<StudentOption> Items, int TotalCount)> SearchStudentsAsync(string search, int pageNumber, int pageSize, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<bool> UnlockAsync(Guid userId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<PasswordChangeOutcome> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<ExternalAccount?> FindByLoginAsync(string provider, string providerKey, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<ExternalAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<Guid?> CreateStudentWithLoginAsync(string email, string displayName, string preferredLanguage, string provider, string providerKey, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<ExternalLoginOutcome> AddLoginAsync(Guid userId, string provider, string providerKey, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<bool> HasLoginAsync(Guid userId, string provider, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}
