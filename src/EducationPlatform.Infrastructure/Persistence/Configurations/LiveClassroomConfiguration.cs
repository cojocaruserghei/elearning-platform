using EducationPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPlatform.Infrastructure.Persistence.Configurations;

public sealed class LiveClassroomConfiguration
    : IEntityTypeConfiguration<LiveClassroom>
{
    public void Configure(EntityTypeBuilder<LiveClassroom> builder)
    {
        builder.ToTable("LiveClassrooms");

        builder.HasKey(classroom => classroom.Id);

        builder.Property(classroom => classroom.Id)
            .ValueGeneratedNever();

        builder.Property(classroom => classroom.CourseSessionId)
            .IsRequired();

        builder.Property(classroom => classroom.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(classroom => classroom.CreatedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(classroom => classroom.ClosedAt)
            .HasColumnType("timestamp with time zone");

        // One classroom per course session.
        builder.HasIndex(classroom => classroom.CourseSessionId)
            .IsUnique();

        builder.HasOne<CourseSession>()
            .WithOne()
            .HasForeignKey<LiveClassroom>(
                classroom => classroom.CourseSessionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
