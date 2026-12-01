using Microsoft.AspNetCore.Identity;

namespace EducationPlatform.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public bool IsActive { get; set; } = true;

    public string DisplayName { get; set; } = string.Empty;
}
