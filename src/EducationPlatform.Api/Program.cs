using EducationPlatform.Api.Endpoints.Identity;
using EducationPlatform.Infrastructure;
using EducationPlatform.Infrastructure.Identity;
using FastEndpoints;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddFastEndpoints();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<IdentitySeeder>();
    await seeder.SeedAsync();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapPost("/api/identity/login", async (
        LoginRequest request,
        SignInManager<ApplicationUser> signInManager) =>
    {
        signInManager.AuthenticationScheme = IdentityConstants.BearerScheme;

        var result = await signInManager.PasswordSignInAsync(
            request.Email,
            request.Password,
            isPersistent: false,
            lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            return Results.Problem(
                result.ToString(),
                statusCode: StatusCodes.Status401Unauthorized);
        }

        return Results.Empty;
    })
    .AllowAnonymous();

app.UseFastEndpoints();
app.MapDefaultEndpoints();

app.Run();
