using System.Data;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Infrastructure.Identity;
using EducationPlatform.Infrastructure.Persistence;
using FastEndpoints;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.Api.Endpoints.Users;

public class UpdateUserRolesEndpoint (
        UserManager<ApplicationUser> userManager, 
        RoleManager<IdentityRole<Guid>> roleManager,
        ICurrentUser currentUser,
        EducationPlatformDbContext dbContext
    ) :Endpoint<UpdateUserRolesRequest>
{
    public override async Task HandleAsync(UpdateUserRolesRequest req, CancellationToken ct)
    {
        if (currentUser.UserId == req.Id)
        {
            AddError("You cannot modify your own roles.");
            await Send.ErrorsAsync(cancellation:ct);
            return;
        }
        
        if (req.Roles.Count == 0)
        {
            AddError("A user must have at least one role.");
            await Send.ErrorsAsync(cancellation:ct);
            return;
        }
        
        var desiredRoles = req.Roles
            .Select(role => role.Trim())
            .ToArray();

        if (desiredRoles.Any(string.IsNullOrWhiteSpace) ||
            desiredRoles.Distinct(StringComparer.OrdinalIgnoreCase).Count()
            != desiredRoles.Length)
        {
            AddError("Role names must be non-empty and unique.");
            await Send.ErrorsAsync(cancellation:ct);
            return;
        }
        
        var user = await userManager.FindByIdAsync(
            req.Id.ToString());

        if (user is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }
        
        foreach (var role in desiredRoles)
        {
            if (await roleManager.RoleExistsAsync(role)) continue;
            AddError($"Role '{role}' does not exist.");
            await Send.ErrorsAsync(cancellation:ct);
            return;
        }
        
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, ct);
        var currentRoles = await userManager.GetRolesAsync(user);

        // Never allow the system to end up without an administrator.
        if (currentRoles.Contains("Admin", StringComparer.OrdinalIgnoreCase) &&
            !desiredRoles.Contains("Admin", StringComparer.OrdinalIgnoreCase))
        {
            var administrators =
                await userManager.GetUsersInRoleAsync("Admin");

            if (administrators.Count(admin => admin.Id != user.Id) == 0)
            {
                await transaction.RollbackAsync(ct);

                AddError("The last administrator cannot be removed.");
                await Send.ErrorsAsync(cancellation:ct);
                return;
            }
        }

        var rolesToRemove = currentRoles
            .Except(desiredRoles, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var rolesToAdd = desiredRoles
            .Except(currentRoles, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (rolesToRemove.Length > 0)
        {
            var result = await userManager.RemoveFromRolesAsync(
                user, rolesToRemove);

            if (!result.Succeeded)
            {
                await transaction.RollbackAsync(ct);

                foreach (var error in result.Errors)
                    AddError(error.Description);

                await Send.ErrorsAsync(cancellation:ct);
                return;
            }
        }

        if (rolesToAdd.Length > 0)
        {
            var result = await userManager.AddToRolesAsync(
                user, rolesToAdd);

            if (!result.Succeeded)
            {
                await transaction.RollbackAsync(ct);

                foreach (var error in result.Errors)
                    AddError(error.Description);

                await Send.ErrorsAsync(cancellation:ct);
                return;
            }
        }
        
        // Invalidate existing refresh tokens when roles change.
        if (rolesToRemove.Length > 0 || rolesToAdd.Length > 0)
        {
            var stampResult =
                await userManager.UpdateSecurityStampAsync(user);

            if (!stampResult.Succeeded)
            {
                await transaction.RollbackAsync(ct);

                foreach (var error in stampResult.Errors)
                    AddError(error.Description);

                await Send.ErrorsAsync(cancellation: ct);
                return;
            }

            // Persist the updated security stamp.
            var updateResult = await userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
            {
                await transaction.RollbackAsync(ct);

                foreach (var error in updateResult.Errors)
                    AddError(error.Description);

                await Send.ErrorsAsync(cancellation: ct);
                return;
            }
        }

        
        await transaction.CommitAsync(ct);
        
        await Send.OkAsync(new
        {
            user.Id,
            user.Email,
            Roles = desiredRoles
        }, ct);

    }

    public override void Configure()
    {
        Post("/api/users/{id:guid}/roles");
        Policies("AdminOnly");
    }
}
