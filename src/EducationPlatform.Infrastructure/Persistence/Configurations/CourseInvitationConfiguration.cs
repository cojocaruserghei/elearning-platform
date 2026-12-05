using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPlatform.Infrastructure.Persistence.Configurations;

/// <summary>Spec 008 data-model.md "Table and indexes".</summary>
public sealed class CourseInvitationConfiguration : IEntityTypeConfiguration<CourseInvitation>
{
    public const string StudentPendingIndex = "IX_CourseInvitations_CourseId_StudentId_Pending";
    public const string EmailPendingIndex = "IX_CourseInvitations_CourseId_Email_Pending";

    private static readonly int Pending = (int)InvitationStatus.Pending;

    public void Configure(EntityTypeBuilder<CourseInvitation> builder)
    {
        builder.ToTable("CourseInvitations", table =>
            table.HasCheckConstraint(
                "CK_CourseInvitations_Target",
                "(\"StudentId\" IS NULL) <> (\"Email\" IS NULL)"));

        builder.HasKey(invitation => invitation.Id);

        builder.Property(invitation => invitation.Id)
            .ValueGeneratedNever();

        builder.Property(invitation => invitation.CourseId)
            .IsRequired();

        builder.Property(invitation => invitation.InvitedByTeacherId)
            .IsRequired();

        builder.Property(invitation => invitation.Email)
            .HasColumnType($"varchar({CourseInvitation.MaxEmailLength})");

        builder.Property(invitation => invitation.TokenHash)
            .HasColumnType($"char({CourseInvitation.TokenHashLength})")
            .IsRequired();

        builder.Property(invitation => invitation.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(invitation => invitation.CreatedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(invitation => invitation.RespondedAt)
            .HasColumnType("timestamp with time zone");

        builder.Ignore(invitation => invitation.IsPending);

        builder.HasIndex(invitation => invitation.TokenHash)
            .IsUnique();

        // FR-005, research R8: at most one Pending invitation per course and target.
        builder.HasIndex(invitation => new { invitation.CourseId, invitation.StudentId })
            .HasDatabaseName(StudentPendingIndex)
            .IsUnique()
            .HasFilter($"\"Status\" = {Pending} AND \"StudentId\" IS NOT NULL");

        builder.HasIndex(invitation => new { invitation.CourseId, invitation.Email })
            .HasDatabaseName(EmailPendingIndex)
            .IsUnique()
            .HasFilter($"\"Status\" = {Pending} AND \"Email\" IS NOT NULL");

        builder.HasIndex(invitation => new { invitation.CourseId, invitation.CreatedAt });
        builder.HasIndex(invitation => new { invitation.StudentId, invitation.Status });
        builder.HasIndex(invitation => new { invitation.Email, invitation.Status });

        builder.HasOne<Course>()
            .WithMany()
            .HasForeignKey(invitation => invitation.CourseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(invitation => invitation.InvitedByTeacherId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(invitation => invitation.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
