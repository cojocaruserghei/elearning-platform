using EducationPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPlatform.Infrastructure.Persistence.Configurations;

/// <summary>Spec 012 data-model.md "CourseFaqItems".</summary>
public sealed class CourseFaqItemConfiguration : IEntityTypeConfiguration<CourseFaqItem>
{
    public void Configure(EntityTypeBuilder<CourseFaqItem> builder)
    {
        builder.ToTable("CourseFaqItems");

        builder.HasKey(item => item.Id);

        builder.Property(item => item.Id)
            .ValueGeneratedNever();

        builder.Property(item => item.CourseId)
            .IsRequired();

        builder.Property(item => item.Question)
            .HasColumnType($"varchar({CourseFaqItem.MaxQuestionLength})")
            .IsRequired();

        builder.Property(item => item.Answer)
            .HasColumnType($"varchar({CourseFaqItem.MaxAnswerLength})")
            .IsRequired();

        builder.Property(item => item.SortOrder)
            .IsRequired();

        builder.Property(item => item.CreatedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(item => item.UpdatedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        // Not unique, so a reorder can rewrite every row in one save.
        builder.HasIndex(item => new { item.CourseId, item.SortOrder });

        builder.HasOne<Course>()
            .WithMany()
            .HasForeignKey(item => item.CourseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
