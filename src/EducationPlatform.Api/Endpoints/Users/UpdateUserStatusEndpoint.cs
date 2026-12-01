using System.Data;
using Microsoft.EntityFrameworkCore;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Infrastructure.Identity;
using EducationPlatform.Infrastructure.Persistence;
using FastEndpoints;
using Microsoft.AspNetCore.Identity;

namespace EducationPlatform.Api.Endpoints.Users;

public sealed class UpdateUserStatusEndpoint(
    UserManager<ApplicationUser> userManager,
    ICurrentUser currentUser,
    EducationPlatformDbContext dbContext)
    : Endpoint<UpdateUserStatusRequest>
{
    public override void Configure()
    {
        Put("/api/users/{id:guid}/status");
        Policies("AdminOnly");
    }

    public override async Task HandleAsync(
        UpdateUserStatusRequest request,
        CancellationToken ct)
    {
        if (currentUser.UserId == request.Id && !request.IsActive)
        {
            AddError("You cannot deactivate your own account.");
            await Send.ErrorsAsync(cancellation: ct);
            return;
        }

        var user = await userManager.FindByIdAsync(
            request.Id.ToString());

        if (user is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        if (user.IsActive == request.IsActive)
        {
            await Send.OkAsync(new
            {
                user.Id,
                user.Email,
                user.IsActive
            }, ct);

            return;
        }

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, ct);

        // Prevent deactivation of the last active administrator.
        if (!request.IsActive &&
            await userManager.IsInRoleAsync(user, "Admin"))
        {
            var administrators =
                await userManager.GetUsersInRoleAsync("Admin");

            var otherActiveAdmins = administrators.Count(admin =>
                admin.Id != user.Id && admin.IsActive);

            if (otherActiveAdmins == 0)
            {
                await transaction.RollbackAsync(ct);

                AddError("The last active administrator cannot be deactivated.");
                await Send.ErrorsAsync(cancellation: ct);
                return;
            }
        }

        user.IsActive = request.IsActive;

        var stampResult = await userManager.UpdateSecurityStampAsync(user);

        if (!stampResult.Succeeded)
        {
            await transaction.RollbackAsync(ct);

            foreach (var error in stampResult.Errors)
                AddError(error.Description);

            await Send.ErrorsAsync(cancellation: ct);
            return;
        }

        // Persist both IsActive and the new security stamp.
        var updateResult = await userManager.UpdateAsync(user);

        if (!updateResult.Succeeded)
        {
            await transaction.RollbackAsync(ct);

            foreach (var error in updateResult.Errors)
                AddError(error.Description);

            await Send.ErrorsAsync(cancellation: ct);
            return;
        }

        await transaction.CommitAsync(ct);

        await Send.OkAsync(new
        {
            user.Id,
            user.Email,
            user.IsActive
        }, ct);
    }
}
