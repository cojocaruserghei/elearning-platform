using EducationPlatform.Application.Notifications;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPlatform.Infrastructure.Persistence.Configurations;

/// <summary>Spec 011 data-model.md, <c>Notification</c>.</summary>
public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public const string DedupKeyIndexName = NotificationConstraints.DedupKeyIndex;

    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");

        builder.HasKey(notification => notification.Id);

        builder.Property(notification => notification.Id)
            .ValueGeneratedNever();

        builder.Property(notification => notification.UserId)
            .IsRequired();

        builder.Property(notification => notification.Type)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(notification => notification.PayloadJson)
            .HasColumnType("jsonb")
            .HasMaxLength(Notification.PayloadMaxLength)
            .IsRequired();

        builder.Property(notification => notification.CombineKey)
            .HasMaxLength(Notification.CombineKeyMaxLength);

        builder.Property(notification => notification.DedupKey)
            .HasMaxLength(Notification.DedupKeyMaxLength);

        builder.Property(notification => notification.CreatedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(notification => notification.ReadAt)
            .HasColumnType("timestamp with time zone");

        builder.Ignore(notification => notification.IsRead);

        // Unread count, list and mark all read.
        builder.HasIndex(notification => new
        {
            notification.UserId,
            notification.ReadAt,
            notification.CreatedAt
        })
            .HasDatabaseName("IX_Notifications_UserId_ReadAt_CreatedAt");

        // One digest per user per day (FR-003).
        builder.HasIndex(notification => notification.DedupKey)
            .IsUnique()
            .HasFilter("\"DedupKey\" IS NOT NULL")
            .HasDatabaseName(DedupKeyIndexName);

        // The open combinable notification (FR-008).
        builder.HasIndex(notification => new
        {
            notification.UserId,
            notification.Type,
            notification.CombineKey
        })
            .HasFilter("\"CombineKey\" IS NOT NULL AND \"ReadAt\" IS NULL")
            .HasDatabaseName("IX_Notifications_UserId_Type_CombineKey");

        // Cleanup after the retention period (FR-009).
        builder.HasIndex(notification => notification.CreatedAt)
            .HasDatabaseName("IX_Notifications_CreatedAt");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(notification => notification.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
