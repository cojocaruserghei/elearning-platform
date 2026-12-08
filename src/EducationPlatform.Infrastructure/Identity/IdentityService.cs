using System.Data;
using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Identity;
using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EducationPlatform.Infrastructure.Identity;

public sealed class IdentityService(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    SignInManager<ApplicationUser> signInManager,
    EducationPlatformDbContext dbContext,
    TimeProvider timeProvider)
    : IIdentityService
{
    // A hash of a random password, so a login for an unknown email costs one password check too (Gap 7).
    private static string? dummyPasswordHash;

    public async Task<Guid?> CreateStudentAsync(
        string email,
        string password,
        string displayName,
        string? preferredLanguage,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            DisplayName = displayName,
            PreferredLanguage = preferredLanguage,
            CreatedAt = timeProvider.GetUtcNow()
        };

        IdentityResult createResult;

        try
        {
            createResult = await userManager.CreateAsync(user, password);
        }
        catch (UniqueConstraintViolationException)
        {
            // Another registration with the same email won the race.
            return null;
        }

        if (!createResult.Succeeded)
        {
            if (createResult.Errors.Any(error =>
                    error.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                        or nameof(IdentityErrorDescriber.DuplicateUserName)))
            {
                return null;
            }

            throw Failed($"Creating user '{email}'", createResult);
        }

        var roleResult = await userManager.AddToRoleAsync(user, IdentityRules.StudentRole);

        if (!roleResult.Succeeded)
        {
            throw Failed($"Assigning role '{IdentityRules.StudentRole}' to '{email}'", roleResult);
        }

        await transaction.CommitAsync(cancellationToken);

        return user.Id;
    }

    public async Task<Guid?> CheckPasswordAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(email);

        if (user is null)
        {
            dummyPasswordHash ??= userManager.PasswordHasher.HashPassword(
                new ApplicationUser(),
                Guid.NewGuid().ToString("N"));

            userManager.PasswordHasher.VerifyHashedPassword(
                new ApplicationUser(),
                dummyPasswordHash,
                password);

            return null;
        }

        // Checks the lockout first, and counts a wrong password toward it (FR-003).
        var result = await signInManager.CheckPasswordSignInAsync(
            user,
            password,
            lockoutOnFailure: true);

        return result.Succeeded && user.IsActive ? user.Id : null;
    }

    public async Task<UserAccount?> FindByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());

        if (user is null)
        {
            return null;
        }

        var roles = await userManager.GetRolesAsync(user);

        return ToAccount(user, roles.Order(StringComparer.Ordinal).ToArray());
    }

    public async Task<UserListPage> ListAsync(
        UserListFilter filter,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToUpperInvariant();

            query = query.Where(user =>
                user.NormalizedEmail!.Contains(search) ||
                user.DisplayName.ToUpper().Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(filter.Role))
        {
            var role = roleManager.NormalizeKey(filter.Role.Trim());

            query = query.Where(user => dbContext.UserRoles.Any(userRole =>
                userRole.UserId == user.Id &&
                dbContext.Roles.Any(storedRole =>
                    storedRole.Id == userRole.RoleId &&
                    storedRole.NormalizedName == role)));
        }

        if (filter.IsActive is { } isActive)
        {
            query = query.Where(user => user.IsActive == isActive);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var users = await query
            .OrderBy(user => user.Email)
            .ThenBy(user => user.Id)
            .Skip((filter.PageNumber - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);

        var userIds = users.Select(user => user.Id).ToArray();

        var roles = await (
                from userRole in dbContext.UserRoles
                join storedRole in dbContext.Roles on userRole.RoleId equals storedRole.Id
                where userIds.Contains(userRole.UserId)
                select new { userRole.UserId, storedRole.Name })
            .ToListAsync(cancellationToken);

        var rolesByUser = roles
            .GroupBy(role => role.UserId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<string>)group
                    .Select(role => role.Name!)
                    .Order(StringComparer.Ordinal)
                    .ToArray());

        var items = users
            .Select(user => ToAccount(
                user,
                rolesByUser.GetValueOrDefault(user.Id, [])))
            .ToArray();

        return new UserListPage(items, totalCount);
    }

    public async Task<RoleChangeOutcome> SetRolesAsync(
        Guid userId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default)
    {
        // Use the stored spelling of each role, so the response shows the stored names (Gap 9).
        var desiredRoles = new List<string>();

        foreach (var role in roles)
        {
            var storedRole = await roleManager.FindByNameAsync(role.Trim());

            if (storedRole?.Name is null)
            {
                return RoleChangeOutcome.UnknownRole;
            }

            desiredRoles.Add(storedRole.Name);
        }

        try
        {
            // Serializable, so two admins can't each remove the other's Admin role at the same time.
            await using var transaction =
                await dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken);

            var user = await userManager.FindByIdAsync(userId.ToString());

            if (user is null)
            {
                return RoleChangeOutcome.UserNotFound;
            }

            var currentRoles = await userManager.GetRolesAsync(user);

            var removesAdmin =
                currentRoles.Contains(IdentityRules.AdminRole, StringComparer.OrdinalIgnoreCase) &&
                !desiredRoles.Contains(IdentityRules.AdminRole, StringComparer.OrdinalIgnoreCase);

            // FR-009: an inactive admin can't administer the system, so only active ones count (Gap 1).
            if (removesAdmin && !await HasOtherActiveAdministratorAsync(user.Id))
            {
                return RoleChangeOutcome.LastActiveAdmin;
            }

            var rolesToRemove = currentRoles
                .Except(desiredRoles, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var rolesToAdd = desiredRoles
                .Except(currentRoles, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (rolesToRemove.Length == 0 && rolesToAdd.Length == 0)
            {
                return RoleChangeOutcome.Updated;
            }

            if (rolesToRemove.Length > 0)
            {
                EnsureSucceeded(
                    await userManager.RemoveFromRolesAsync(user, rolesToRemove),
                    $"Removing roles from '{user.Email}'");
            }

            if (rolesToAdd.Length > 0)
            {
                EnsureSucceeded(
                    await userManager.AddToRolesAsync(user, rolesToAdd),
                    $"Adding roles to '{user.Email}'");
            }

            // Existing refresh tokens stop working (FR-006). This also saves the user.
            EnsureSucceeded(
                await userManager.UpdateSecurityStampAsync(user),
                $"Updating the security stamp of '{user.Email}'");

            await transaction.CommitAsync(cancellationToken);

            return RoleChangeOutcome.Updated;
        }
        catch (Exception exception) when (IsConcurrentChange(exception))
        {
            return RoleChangeOutcome.ConcurrentChange;
        }
    }

    public async Task<StatusChangeOutcome> SetActiveAsync(
        Guid userId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var transaction =
                await dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken);

            var user = await userManager.FindByIdAsync(userId.ToString());

            if (user is null)
            {
                return StatusChangeOutcome.UserNotFound;
            }

            if (user.IsActive == isActive)
            {
                return StatusChangeOutcome.Updated;
            }

            if (!isActive &&
                await userManager.IsInRoleAsync(user, IdentityRules.AdminRole) &&
                !await HasOtherActiveAdministratorAsync(user.Id))
            {
                return StatusChangeOutcome.LastActiveAdmin;
            }

            user.IsActive = isActive;

            // Saves IsActive with the new stamp, so existing refresh tokens stop working (FR-006).
            EnsureSucceeded(
                await userManager.UpdateSecurityStampAsync(user),
                $"Updating the status of '{user.Email}'");

            await transaction.CommitAsync(cancellationToken);

            return StatusChangeOutcome.Updated;
        }
        catch (Exception exception) when (IsConcurrentChange(exception))
        {
            return StatusChangeOutcome.ConcurrentChange;
        }
    }

    public async Task<IReadOnlyList<AccountMatch>> FindByEmailsAsync(
        IReadOnlyCollection<string> normalizedEmails,
        CancellationToken cancellationToken = default)
    {
        if (normalizedEmails.Count == 0)
        {
            return [];
        }

        var keys = normalizedEmails
            .Select(email => userManager.NormalizeEmail(email.Trim()))
            .Distinct()
            .ToArray();

        return await MatchesAsync(
            dbContext.Users.Where(user => keys.Contains(user.NormalizedEmail!)),
            cancellationToken);
    }

    public async Task<IReadOnlyList<AccountMatch>> FindByIdsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        if (userIds.Count == 0)
        {
            return [];
        }

        var ids = userIds.Distinct().ToArray();

        return await MatchesAsync(
            dbContext.Users.Where(user => ids.Contains(user.Id)),
            cancellationToken);
    }

    public async Task<(IReadOnlyList<StudentOption> Items, int TotalCount)> SearchStudentsAsync(
        string search,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var text = search.Trim();
        var upper = text.ToUpperInvariant();
        var emailKey = userManager.NormalizeEmail(text);
        var studentRole = roleManager.NormalizeKey(IdentityRules.StudentRole);

        // 008 research R9: a display name that contains the text, or an email that equals it. Never a
        // partial email, so the search can't reveal addresses one letter at a time.
        var query = dbContext.Users
            .AsNoTracking()
            .Where(user => user.IsActive)
            .Where(user => dbContext.UserRoles.Any(userRole =>
                userRole.UserId == user.Id &&
                dbContext.Roles.Any(storedRole =>
                    storedRole.Id == userRole.RoleId &&
                    storedRole.NormalizedName == studentRole)))
            .Where(user =>
                user.DisplayName.ToUpper().Contains(upper) ||
                user.NormalizedEmail == emailKey);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(user => user.DisplayName)
            .ThenBy(user => user.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(user => new StudentOption(user.Id, user.DisplayName, null))
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<bool> UnlockAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());

        if (user is null)
        {
            return false;
        }

        EnsureSucceeded(
            await userManager.SetLockoutEndDateAsync(user, null),
            $"Unlocking '{user.Email}'");

        EnsureSucceeded(
            await userManager.ResetAccessFailedCountAsync(user),
            $"Resetting failed logins of '{user.Email}'");

        return true;
    }

    public async Task<PasswordChangeOutcome> ChangePasswordAsync(
        Guid userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());

        if (user is null || !user.IsActive)
        {
            return PasswordChangeOutcome.Of(PasswordChangeStatus.NotFound);
        }

        // ChangePasswordAsync checks the current password itself and updates the security stamp. A wrong
        // current password isn't counted toward the lockout (research R7).
        var result = await userManager.ChangePasswordAsync(user, currentPassword, newPassword);

        if (result.Succeeded)
        {
            return PasswordChangeOutcome.Of(PasswordChangeStatus.Changed);
        }

        if (result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.PasswordMismatch)))
        {
            return PasswordChangeOutcome.Of(PasswordChangeStatus.WrongPassword);
        }

        if (result.Errors.Any(error => error.Code.StartsWith("Password", StringComparison.Ordinal)))
        {
            return new PasswordChangeOutcome(
                PasswordChangeStatus.Rejected,
                [.. result.Errors.Select(error => error.Description)]);
        }

        throw Failed($"Changing the password of user {userId}", result);
    }

    public async Task<ExternalAccount?> FindByLoginAsync(
        string provider,
        string providerKey,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByLoginAsync(provider, providerKey);

        return user is null ? null : ToExternalAccount(user);
    }

    public async Task<ExternalAccount?> FindByEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(email.Trim());

        return user is null ? null : ToExternalAccount(user);
    }

    public async Task<Guid?> CreateStudentWithLoginAsync(
        string email,
        string displayName,
        string preferredLanguage,
        string provider,
        string providerKey,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // 023 BR-003: no password. Google has verified the address (research R5 step 4).
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            DisplayName = displayName,
            PreferredLanguage = preferredLanguage,
            CreatedAt = timeProvider.GetUtcNow()
        };

        try
        {
            var createResult = await userManager.CreateAsync(user);

            if (!createResult.Succeeded)
            {
                if (createResult.Errors.Any(error =>
                        error.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                            or nameof(IdentityErrorDescriber.DuplicateUserName)))
                {
                    return DiscardDuplicate();
                }

                throw Failed("Creating an account with an external login", createResult);
            }

            EnsureSucceeded(
                await userManager.AddToRoleAsync(user, IdentityRules.StudentRole),
                $"Assigning role '{IdentityRules.StudentRole}' to a new external account");

            var loginResult = await userManager.AddLoginAsync(
                user,
                new UserLoginInfo(provider, providerKey, provider));

            if (!loginResult.Succeeded)
            {
                if (IsDuplicateLogin(loginResult))
                {
                    return DiscardDuplicate();
                }

                throw Failed("Adding the external login to a new account", loginResult);
            }
        }
        catch (Exception exception) when (exception is UniqueConstraintViolationException ||
                                          IsConcurrentChange(exception))
        {
            // Another first sign-in for the same address or login won the race.
            return DiscardDuplicate();
        }

        await transaction.CommitAsync(cancellationToken);

        return user.Id;
    }

    public async Task<ExternalLoginOutcome> AddLoginAsync(
        Guid userId,
        string provider,
        string providerKey,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString())
                   ?? throw new InvalidOperationException($"User {userId} was not found.");

        try
        {
            // Saves through the scoped context, so whatever the caller queued (023 research R6) is
            // stored with the login.
            var result = await userManager.AddLoginAsync(user, new UserLoginInfo(provider, providerKey, provider));

            if (result.Succeeded)
            {
                return ExternalLoginOutcome.Added;
            }

            if (IsDuplicateLogin(result) ||
                result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.ConcurrencyFailure)))
            {
                DiscardDuplicate();
                return ExternalLoginOutcome.Duplicate;
            }

            throw Failed($"Adding an external login to user {userId}", result);
        }
        catch (Exception exception) when (exception is UniqueConstraintViolationException ||
                                          IsConcurrentChange(exception))
        {
            DiscardDuplicate();
            return ExternalLoginOutcome.Duplicate;
        }
    }

    public Task<bool> HasLoginAsync(
        Guid userId,
        string provider,
        CancellationToken cancellationToken = default) =>
        dbContext.UserLogins.AnyAsync(
            login => login.UserId == userId && login.LoginProvider == provider,
            cancellationToken);

    private static ExternalAccount ToExternalAccount(ApplicationUser user) =>
        new(
            user.Id,
            user.Email ?? string.Empty,
            user.DisplayName,
            user.IsActive,
            user.PreferredLanguage);

    private static bool IsDuplicateLogin(IdentityResult result) =>
        result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.LoginAlreadyAssociated));

    /// <summary>
    /// Forgets the unsaved work of a write that lost a race, including anything the caller queued for
    /// the same save (023 research R6), so a later save cannot store it.
    /// </summary>
    private Guid? DiscardDuplicate()
    {
        dbContext.ChangeTracker.Clear();
        return null;
    }

    private async Task<bool> HasOtherActiveAdministratorAsync(Guid userId)
    {
        var administrators = await userManager.GetUsersInRoleAsync(IdentityRules.AdminRole);

        return administrators.Any(administrator =>
            administrator.Id != userId && administrator.IsActive);
    }

    private async Task<IReadOnlyList<AccountMatch>> MatchesAsync(
        IQueryable<ApplicationUser> users,
        CancellationToken cancellationToken)
    {
        var studentRole = roleManager.NormalizeKey(IdentityRules.StudentRole);

        var rows = await users
            .AsNoTracking()
            .Select(user => new
            {
                user.Id,
                user.Email,
                user.DisplayName,
                user.IsActive,
                IsStudent = dbContext.UserRoles.Any(userRole =>
                    userRole.UserId == user.Id &&
                    dbContext.Roles.Any(storedRole =>
                        storedRole.Id == userRole.RoleId &&
                        storedRole.NormalizedName == studentRole))
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new AccountMatch(
                row.Id,
                (row.Email ?? string.Empty).Trim().ToLowerInvariant(),
                row.DisplayName,
                row.IsActive,
                row.IsStudent))
            .ToArray();
    }

    private static UserAccount ToAccount(
        ApplicationUser user,
        IReadOnlyList<string> roles) =>
        new(
            user.Id,
            user.Email ?? string.Empty,
            user.UserName ?? string.Empty,
            user.DisplayName,
            user.EmailConfirmed,
            user.IsActive,
            user.LockoutEnd,
            roles,
            user.AvatarKey,
            user.CreatedAt,
            user.PreferredLanguage);

    // A serializable transaction that lost to another one, or a stale concurrency stamp.
    private static bool IsConcurrentChange(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is ConcurrencyConflictException or DbUpdateConcurrencyException ||
                current is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure })
            {
                return true;
            }
        }

        return false;
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
        {
            throw Failed(operation, result);
        }
    }

    private static InvalidOperationException Failed(string operation, IdentityResult result) =>
        new($"{operation} failed: {string.Join("; ", result.Errors.Select(error => error.Description))}");
}
