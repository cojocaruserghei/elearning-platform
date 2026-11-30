using EducationPlatform.Application.Courses.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace EducationPlatform.Infrastructure.Identity;

public sealed class IdentityTeacherValidator(
    UserManager<ApplicationUser> userManager) : ITeacherValidator
{
    public async Task<bool> IsActiveTeacherAsync(
        Guid teacherId,
        CancellationToken cancellationToken = default)
    {
        var teacher = await userManager.FindByIdAsync(teacherId.ToString());

        return teacher is { IsActive: true } &&
               await userManager.IsInRoleAsync(teacher, "Teacher");
    }
}
