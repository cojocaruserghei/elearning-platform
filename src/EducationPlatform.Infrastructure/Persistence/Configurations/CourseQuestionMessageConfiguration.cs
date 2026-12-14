using EducationPlatform.Domain.Entities;
using EducationPlatform.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPlatform.Infrastructure.Persistence.Configurations;

/// <summary>029 data-model.md "CourseQuestionMessage".</summary>
public sealed class CourseQuestionMessageConfiguration : IEntityTypeConfiguration<CourseQuestionMessage>
{
    public void Configure(EntityTypeBuilder<CourseQuestionMessage> builder)
    {
        builder.ToTable("CourseQuestionMessages");

        builder.HasKey(message => message.Id);

        builder.Property(message => message.Id)
            .ValueGeneratedNever();

        builder.Property(message => message.IsReply)
            .IsRequired();

        builder.Property(message => message.Text)
            .HasColumnType($"varchar({CourseQuestion.MaxReplyLength})")
            .IsRequired();

        builder.Property(message => message.SentAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(message => message.EditedAt)
            .HasColumnType("timestamp with time zone");

        builder.HasIndex(message => new { message.QuestionId, message.SentAt, message.Id });

        // Deleting a question deletes its conversation (FR-025).
        builder.HasOne<CourseQuestion>()
            .WithMany()
            .HasForeignKey(message => message.QuestionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(message => message.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
