using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPlatform.Infrastructure.Persistence.Configurations;

/// <summary>Spec 013 data-model.md "Table <c>SessionRecordings</c>".</summary>
public sealed class SessionRecordingConfiguration : IEntityTypeConfiguration<SessionRecording>
{
    public const string OpenIndex = "IX_SessionRecordings_Status_Open";
    public const string ReadyCheck = "CK_SessionRecordings_Ready";

    private static readonly int Recording = (int)RecordingStatus.Recording;
    private static readonly int Processing = (int)RecordingStatus.Processing;
    private static readonly int Ready = (int)RecordingStatus.Ready;

    public void Configure(EntityTypeBuilder<SessionRecording> builder)
    {
        builder.ToTable("SessionRecordings", table =>
        {
            table.HasCheckConstraint(
                ReadyCheck,
                $"\"Status\" <> {Ready} OR (\"PlaylistKey\" IS NOT NULL AND \"DurationSeconds\" IS NOT NULL AND \"SizeBytes\" IS NOT NULL)");
            table.HasCheckConstraint("CK_SessionRecordings_DurationSeconds", "\"DurationSeconds\" IS NULL OR \"DurationSeconds\" >= 0");
            table.HasCheckConstraint("CK_SessionRecordings_SizeBytes", "\"SizeBytes\" IS NULL OR \"SizeBytes\" >= 0");
        });

        builder.HasKey(recording => recording.Id);

        builder.Property(recording => recording.Id)
            .ValueGeneratedNever();

        builder.Property(recording => recording.CourseSessionId)
            .IsRequired();

        builder.Property(recording => recording.EgressId)
            .HasColumnType($"varchar({SessionRecording.MaxEgressIdLength})");

        builder.Property(recording => recording.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(recording => recording.StorageKeyPrefix)
            .HasColumnType($"varchar({SessionRecording.MaxStorageKeyPrefixLength})")
            .IsRequired();

        builder.Property(recording => recording.PlaylistKey)
            .HasColumnType($"varchar({SessionRecording.MaxPlaylistKeyLength})");

        builder.Property(recording => recording.FailureReason)
            .HasColumnType($"varchar({SessionRecording.MaxFailureReasonLength})");

        builder.Property(recording => recording.StartedAt)
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(recording => recording.EndedAt)
            .HasColumnType("timestamp with time zone");

        builder.Property(recording => recording.DeletedAt)
            .HasColumnType("timestamp with time zone");

        builder.Ignore(recording => recording.IsFinished);

        // The webhook, the stop job and the sweep can change the same row (data-model.md).
        builder.Property<uint>("Version")
            .IsRowVersion();

        builder.HasIndex(recording => recording.EgressId)
            .IsUnique()
            .HasFilter("\"EgressId\" IS NOT NULL");

        builder.HasIndex(recording => new { recording.CourseSessionId, recording.StartedAt });

        // The sweep of recordings a missed webhook left open (research R4).
        builder.HasIndex(recording => recording.Status)
            .HasDatabaseName(OpenIndex)
            .HasFilter($"\"Status\" IN ({Recording}, {Processing})");

        builder.HasOne<CourseSession>()
            .WithMany()
            .HasForeignKey(recording => recording.CourseSessionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
