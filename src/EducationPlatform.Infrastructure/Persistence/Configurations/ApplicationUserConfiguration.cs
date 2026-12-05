using EducationPlatform.Application.Identity;
using EducationPlatform.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPlatform.Infrastructure.Persistence.Configurations;

public sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(user => user.IsActive)
            .HasDefaultValue(true);

        // 005 Gap 14.
        builder.Property(user => user.DisplayName)
            .IsRequired()
            .HasMaxLength(IdentityRules.MaxDisplayNameLength);
    }
}
