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
