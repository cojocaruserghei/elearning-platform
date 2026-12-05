using EducationPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPlatform.Infrastructure.Persistence.Configurations;

public sealed class CourseSessionConfiguration
    : IEntityTypeConfiguration<CourseSession>
{
    public void Configure(EntityTypeBuilder<CourseSession> builder)
    {
        builder.ToTable("CourseSessions");

        builder.HasKey(session => session.Id);

        builder.Property(session => session.Id)
            .ValueGeneratedNever();

        builder.Property(session => session.CourseId)
            .IsRequired();

        builder.Property(session => session.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(session => session.Description)
            .HasMaxLength(4000);

        builder.Property(session => session.StartsAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(session => session.EndsAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(session => session.LastChangeReason)
            .HasMaxLength(CourseSession.MaxChangeReasonLength);

        builder.Property(session => session.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(session => session.CreatedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(session => session.UpdatedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        // Optimistic concurrency on PostgreSQL's xmin system column: archiving a course and starting
        // one of its sessions can't both win (001 FR-006a).
        builder.Property<uint>("Version")
            .IsRowVersion();

        // Serves the per-course status filters and the public catalog's next-session lookup (006 R4). It
        // starts with CourseId, so it also covers the CourseId foreign key.
        builder.HasIndex(session => new { session.CourseId, session.Status, session.StartsAt });

        builder.HasIndex(session => session.StartsAt);
    }
}
