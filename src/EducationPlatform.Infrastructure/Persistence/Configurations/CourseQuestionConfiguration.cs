using EducationPlatform.Domain.Entities;
using EducationPlatform.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPlatform.Infrastructure.Persistence.Configurations;

/// <summary>029 data-model.md "CourseQuestion" and "QuestionSource".</summary>
public sealed class CourseQuestionConfiguration : IEntityTypeConfiguration<CourseQuestion>
{
    public void Configure(EntityTypeBuilder<CourseQuestion> builder)
    {
        builder.ToTable("CourseQuestions", table =>
        {
            table.HasCheckConstraint("CK_CourseQuestions_Status", "\"Status\" IN (1, 2, 3)");
            table.HasCheckConstraint(
                "CK_CourseQuestions_WaitingSince",
                "(\"Status\" = 1) = (\"WaitingSince\" IS NOT NULL)");
        });

        builder.HasKey(question => question.Id);

        builder.Property(question => question.Id)
            .ValueGeneratedNever();

        builder.Property(question => question.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(question => question.CreatedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(question => question.LastMessageAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(question => question.WaitingSince)
            .HasColumnType("timestamp with time zone");

        // No foreign keys: the question outlives its source (research R7).
        builder.OwnsOne(question => question.Source, source =>
        {
            source.Property(x => x.Kind)
                .HasColumnName("SourceKind")
                .HasConversion<int>()
                .IsRequired();
            source.Property(x => x.ItemId)
                .HasColumnName("SourceItemId");
            source.Property(x => x.Title)
                .HasColumnName("SourceTitle")
                .HasColumnType($"varchar({QuestionSource.MaxTitleLength})")
                .IsRequired();
            source.Property(x => x.TimeSeconds)
                .HasColumnName("SourceTimeSeconds");
            source.Property(x => x.ClassroomId)
                .HasColumnName("SourceClassroomId");
            source.Property(x => x.SenderName)
                .HasColumnName("SourceSenderName")
                .HasColumnType($"varchar({QuestionSource.MaxSenderNameLength})");
            source.Property(x => x.Excerpt)
                .HasColumnName("SourceExcerpt")
                .HasColumnType($"varchar({QuestionSource.MaxExcerptLength})");
        });

        // The student's list and the limit of waiting questions.
        builder.HasIndex(question => new { question.CourseId, question.StudentId, question.LastMessageAt });

        // The teacher's list and the waiting number.
        builder.HasIndex(question => new { question.CourseId, question.Status, question.WaitingSince });

        builder.HasOne<Course>()
            .WithMany()
            .HasForeignKey(question => question.CourseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(question => question.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
