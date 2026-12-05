using EducationPlatform.Domain.Entities;
using EducationPlatform.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPlatform.Infrastructure.Persistence.Configurations;

public sealed class EnrollmentConfiguration : IEntityTypeConfiguration<Enrollment>
{
    public void Configure(EntityTypeBuilder<Enrollment> builder)
    {
        builder.ToTable("Enrollments");

        builder.HasKey(enrollment => enrollment.Id);

        builder.Property(enrollment => enrollment.Id)
            .ValueGeneratedNever();

        builder.Property(enrollment => enrollment.CourseId)
            .IsRequired();

        builder.Property(enrollment => enrollment.StudentId)
            .IsRequired();

        builder.Property(enrollment => enrollment.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(enrollment => enrollment.EnrolledAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(enrollment => enrollment.WithdrawnAt)
            .HasColumnType("timestamp with time zone");

        // No foreign key: the remover is audit data, and Identity users are never deleted.
        builder.Property(enrollment => enrollment.RemovedBy);

        builder.Ignore(enrollment => enrollment.IsBlocked);

        // One enrollment record per student and course.
        builder.HasIndex(enrollment => new
        {
            enrollment.CourseId,
            enrollment.StudentId
        })
            .IsUnique();

        builder.HasIndex(enrollment => enrollment.StudentId);
        builder.HasIndex(enrollment => enrollment.CourseId);

        builder.HasOne(enrollment => enrollment.Course)
            .WithMany()
            .HasForeignKey(enrollment => enrollment.CourseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(enrollment => enrollment.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
