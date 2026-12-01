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
            .HasMaxLength(2000)
            .IsRequired();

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
