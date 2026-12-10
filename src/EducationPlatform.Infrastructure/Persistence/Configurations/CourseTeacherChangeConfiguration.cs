using EducationPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPlatform.Infrastructure.Persistence.Configurations;

/// <summary>Spec 027 data-model.md "CourseTeacherChange".</summary>
public sealed class CourseTeacherChangeConfiguration : IEntityTypeConfiguration<CourseTeacherChange>
{
    public void Configure(EntityTypeBuilder<CourseTeacherChange> builder)
    {
        builder.ToTable("CourseTeacherChanges");

        builder.HasKey(change => change.Id);

        builder.Property(change => change.Id)
            .ValueGeneratedNever();

        builder.Property(change => change.CourseId)
            .IsRequired();

        builder.Property(change => change.ChangedByUserId)
            .IsRequired();

        builder.Property(change => change.PreviousTeacherId)
            .IsRequired();

        builder.Property(change => change.NewTeacherId)
            .IsRequired();

        builder.Property(change => change.ChangedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasIndex(change => new { change.CourseId, change.ChangedAt });

        // Unlike the course's content, the history goes with a deleted Draft course (027 research R4).
        builder.HasOne<Course>()
            .WithMany()
            .HasForeignKey(change => change.CourseId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
