using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPlatform.Infrastructure.Persistence.Configurations;

/// <summary>Spec 012 data-model.md "CourseMaterials".</summary>
public sealed class CourseMaterialConfiguration : IEntityTypeConfiguration<CourseMaterial>
{
    public const string PendingIndex = "IX_CourseMaterials_ScanStatus_UploadedAt_Pending";

    private static readonly int Pending = (int)ScanStatus.Pending;

    public void Configure(EntityTypeBuilder<CourseMaterial> builder)
    {
        builder.ToTable("CourseMaterials", table =>
            table.HasCheckConstraint("CK_CourseMaterials_SizeBytes", "\"SizeBytes\" > 0"));

        builder.HasKey(material => material.Id);

        builder.Property(material => material.Id)
            .ValueGeneratedNever();

        builder.Property(material => material.CourseId)
            .IsRequired();

        builder.Property(material => material.Title)
            .HasColumnType($"varchar({CourseMaterial.MaxTitleLength})");

        builder.Property(material => material.Description)
            .HasColumnType($"varchar({CourseMaterial.MaxDescriptionLength})");

        builder.Property(material => material.FileName)
            .HasColumnType($"varchar({CourseMaterial.MaxFileNameLength})")
            .IsRequired();

        builder.Property(material => material.ContentType)
            .HasColumnType($"varchar({CourseMaterial.MaxContentTypeLength})")
            .IsRequired();

        builder.Property(material => material.SizeBytes)
            .IsRequired();

        builder.Property(material => material.StorageKey)
            .HasColumnType($"varchar({CourseMaterial.MaxStorageKeyLength})")
            .IsRequired();

        builder.Property(material => material.ScanStatus)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(material => material.UploadedById)
            .IsRequired();

        builder.Property(material => material.UploadedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(material => material.ScannedAt)
            .HasColumnType("timestamp with time zone");

        builder.Ignore(material => material.CountsTowardQuota);
        builder.Ignore(material => material.DisplayName);

        builder.HasIndex(material => material.StorageKey)
            .IsUnique();

        builder.HasIndex(material => new { material.CourseId, material.UploadedAt });

        // The sweep of materials still waiting for a scan (research R6).
        builder.HasIndex(material => new { material.ScanStatus, material.UploadedAt })
            .HasDatabaseName(PendingIndex)
            .HasFilter($"\"ScanStatus\" = {Pending}");

        builder.HasOne<Course>()
            .WithMany()
            .HasForeignKey(material => material.CourseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(material => material.UploadedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
