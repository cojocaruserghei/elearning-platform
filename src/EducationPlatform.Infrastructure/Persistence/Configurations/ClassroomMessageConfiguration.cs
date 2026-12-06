using EducationPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPlatform.Infrastructure.Persistence.Configurations;

public sealed class ClassroomMessageConfiguration
    : IEntityTypeConfiguration<ClassroomMessage>
{
    public void Configure(EntityTypeBuilder<ClassroomMessage> builder)
    {
        builder.ToTable("ClassroomMessages");

        builder.HasKey(message => message.Id);

        builder.Property(message => message.Id)
            .ValueGeneratedNever();

        builder.Property(message => message.ClassroomId)
            .IsRequired();

        builder.Property(message => message.SenderId)
            .IsRequired();

        builder.Property(message => message.SenderDisplayName)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(message => message.Content)
            .HasMaxLength(ClassroomMessage.MaxContentLength)
            .IsRequired();

        // 017 data-model.md ClassroomMessage.SharedMaterialId: a deleted material leaves the message.
        builder.Property(message => message.SharedMaterialId);

        builder.HasOne<CourseMaterial>()
            .WithMany()
            .HasForeignKey(message => message.SharedMaterialId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(message => message.SharedMaterialId);

        builder.Property(message => message.SentAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasOne<LiveClassroom>()
            .WithMany()
            .HasForeignKey(message => message.ClassroomId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(message => new
        {
            message.ClassroomId,
            message.SentAt
        });
    }
}
