using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace EducationPlatform.Infrastructure.Identity;

public sealed class IdentitySeeder(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    IConfiguration configuration,
    IHostEnvironment environment,
    TimeProvider timeProvider)
{
    private static readonly string[] Roles =
    [
        "Admin",
        "Teacher",
        "Student"
    ];

    public async Task SeedAsync()
    {
        // Roles must exist in every environment.
        foreach (var role in Roles)
        {
            if (await roleManager.RoleExistsAsync(role))
                continue;

            var result = await roleManager.CreateAsync(
                new IdentityRole<Guid>(role));

            EnsureSuccess(result, $"Creating role '{role}'");
        }

        // Predefined accounts are strictly Development-only.
        if (!environment.IsDevelopment())
            return;

        var usersSection = configuration.GetSection(
            "Identity:DevelopmentUsers");

        foreach (var userSection in usersSection.GetChildren())
        {
            var email = userSection["Email"];
            var password = userSection["Password"];
            var role = userSection["Role"];

            // 005 Gap 2: the live classroom needs a display name (004 returns 400 without one).
            var displayName = string.IsNullOrWhiteSpace(userSection["DisplayName"])
                ? email?.Trim()
                : userSection["DisplayName"]!.Trim();

            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password) ||
                string.IsNullOrWhiteSpace(role))
            {
                throw new InvalidOperationException(
                    $"Incomplete development user configuration: " +
                    $"{userSection.Path}");
            }

            if (!Roles.Contains(role, StringComparer.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Unknown role '{role}' for development user '{email}'.");
            }

            var user = await userManager.FindByEmailAsync(email);

            if (user is null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    DisplayName = displayName!,
                    CreatedAt = timeProvider.GetUtcNow()
                };

                var createResult = await userManager.CreateAsync(
                    user,
                    password);

                EnsureSuccess(createResult, $"Creating user '{email}'");
            }
            else if (string.IsNullOrWhiteSpace(user.DisplayName))
            {
                // Seeded before display names were set.
                user.DisplayName = displayName!;

                var updateResult = await userManager.UpdateAsync(user);

                EnsureSuccess(updateResult, $"Setting the display name of '{email}'");
            }

            if (!await userManager.IsInRoleAsync(user, role))
            {
                var roleResult = await userManager.AddToRoleAsync(user, role);

                EnsureSuccess(
                    roleResult,
                    $"Assigning role '{role}' to '{email}'");
            }
        }
    }

    private static void EnsureSuccess(
        IdentityResult result,
        string operation)
    {
        if (result.Succeeded)
            return;

        var errors = string.Join(
            "; ",
            result.Errors.Select(error => error.Description));

        throw new InvalidOperationException(
            $"{operation} failed: {errors}");
    }
}
