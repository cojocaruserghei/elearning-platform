using EducationPlatform.Infrastructure.Identity;
using EducationPlatform.Infrastructure.Persistence;
using FastEndpoints;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.Api.Endpoints.Identity;

public class RegisterEndpoint(
    UserManager<ApplicationUser> userManager,
    EducationPlatformDbContext dbContext)
    : Endpoint<RegisterRequest>
{
    public override void Configure()
    {
        Post("/api/identity/register");
        AllowAnonymous();
    }

    public override async Task HandleAsync(RegisterRequest req, CancellationToken ct)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(ct);
        var user = new ApplicationUser
        {
            UserName = req.Email,
            Email = req.Email,
        };
        
        var createResult = await userManager.CreateAsync(user, req.Password);
        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
                AddError(error.Description);

            await Send.ErrorsAsync(cancellation: ct);
            return;
        }
        
        var roleResult = await userManager.AddToRoleAsync(
            user,
            "Student");

        if (!roleResult.Succeeded)
        {
            foreach (var error in roleResult.Errors)
                AddError(error.Description);

            await Send.ErrorsAsync(cancellation: ct);
            return;
        }
        
        await transaction.CommitAsync(ct);
        await Send.OkAsync(cancellation: ct);
    }
}
