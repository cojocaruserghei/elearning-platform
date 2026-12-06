using EducationPlatform.Application.Identity;
using EducationPlatform.Application.Profiles;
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

        // 014 data-model.md "ApplicationUser".
        builder.Property(user => user.Bio)
            .HasColumnType($"varchar({ProfileRules.MaxBioLength})");

        builder.Property(user => user.PreferredLanguage)
            .HasColumnType($"varchar({ProfileRules.LanguageLength})");

        builder.Property(user => user.CreatedAt)
            .IsRequired();

        builder.Property(user => user.AvatarKey)
            .HasColumnType($"varchar({ProfileRules.MaxAvatarKeyLength})");

        builder.Property(user => user.PendingAvatarKey)
            .HasColumnType($"varchar({ProfileRules.MaxAvatarKeyLength})");

        builder.Property(user => user.AvatarScanStatus)
            .HasConversion<int?>();

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "CK_AspNetUsers_PreferredLanguage",
                "\"PreferredLanguage\" IS NULL OR \"PreferredLanguage\" IN ('en', 'ro', 'ru')");
            table.HasCheckConstraint(
                "CK_AspNetUsers_AvatarScanStatus",
                "\"AvatarScanStatus\" IS NULL OR \"AvatarScanStatus\" IN (1, 2, 3)");
        });
    }
}
