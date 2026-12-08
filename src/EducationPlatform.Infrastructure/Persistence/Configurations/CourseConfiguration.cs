using EducationPlatform.Domain.Entities;
using EducationPlatform.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPlatform.Infrastructure.Persistence.Configurations;

public sealed class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> builder)
    {
        builder.ToTable("Courses");

        builder.HasKey(course => course.Id);

        builder.Property(course => course.Id)
            .ValueGeneratedNever();

        builder.Property(course => course.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(course => course.Description)
            .HasMaxLength(4000);

        builder.Property(course => course.TeacherId)
            .IsRequired();

        builder.Property(course => course.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(course => course.CreatedAt)
            .IsRequired()
            .HasColumnType("timestamp with time zone");

        builder.Property(course => course.UpdatedAt)
            .IsRequired()
            .HasColumnType("timestamp with time zone");

        // 019 data-model.md: the cover. The pending crop area is four columns behind private fields.
        builder.Property(course => course.CoverId);

        builder.Property(course => course.PendingCoverUploadId);

        builder.Property(course => course.CoverUploadStatus)
            .HasConversion<int?>();

        builder.Ignore(course => course.PendingCoverCrop);

        builder.Property<int?>("_pendingCoverCropX").HasColumnName("PendingCoverCropX");
        builder.Property<int?>("_pendingCoverCropY").HasColumnName("PendingCoverCropY");
        builder.Property<int?>("_pendingCoverCropWidth").HasColumnName("PendingCoverCropWidth");
        builder.Property<int?>("_pendingCoverCropHeight").HasColumnName("PendingCoverCropHeight");

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_Courses_CoverUploadStatus",
            "\"CoverUploadStatus\" IS NULL OR \"CoverUploadStatus\" IN (1, 2)"));

        // For the rescan sweep of uploads stuck in Scanning.
        builder.HasIndex(course => course.PendingCoverUploadId)
            .HasFilter("\"PendingCoverUploadId\" IS NOT NULL");

        // Optimistic concurrency on PostgreSQL's xmin system column (019 research R7): a finishing cover
        // job and a newer upload or remove can't overwrite each other.
        builder.Property<uint>("Version")
            .IsRowVersion();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(course => course.TeacherId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(course => course.Sessions)
            .WithOne()
            .HasForeignKey(session => session.CourseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(course => course.Sessions)
            .HasField("_sessions")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(course => course.TeacherId);

        builder.HasIndex(course => course.Status);
    }
}
