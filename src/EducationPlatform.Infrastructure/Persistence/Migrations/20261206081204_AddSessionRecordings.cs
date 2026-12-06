using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPlatform.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261206081204_AddSessionRecordings : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SessionRecordings",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CourseSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                EgressId = table.Column<string>(type: "varchar(64)", nullable: true),
                Status = table.Column<int>(type: "integer", nullable: false),
                StorageKeyPrefix = table.Column<string>(type: "varchar(200)", nullable: false),
                PlaylistKey = table.Column<string>(type: "varchar(300)", nullable: true),
                DurationSeconds = table.Column<int>(type: "integer", nullable: true),
                SizeBytes = table.Column<long>(type: "bigint", nullable: true),
                StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                EndedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                FailureReason = table.Column<string>(type: "varchar(500)", nullable: true),
                DeletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SessionRecordings", x => x.Id);
                table.CheckConstraint("CK_SessionRecordings_DurationSeconds", "\"DurationSeconds\" IS NULL OR \"DurationSeconds\" >= 0");
                table.CheckConstraint("CK_SessionRecordings_Ready", "\"Status\" <> 2 OR (\"PlaylistKey\" IS NOT NULL AND \"DurationSeconds\" IS NOT NULL AND \"SizeBytes\" IS NOT NULL)");
                table.CheckConstraint("CK_SessionRecordings_SizeBytes", "\"SizeBytes\" IS NULL OR \"SizeBytes\" >= 0");
                table.ForeignKey(
                    name: "FK_SessionRecordings_CourseSessions_CourseSessionId",
                    column: x => x.CourseSessionId,
                    principalTable: "CourseSessions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_SessionRecordings_CourseSessionId_StartedAt",
            table: "SessionRecordings",
            columns: new[] { "CourseSessionId", "StartedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_SessionRecordings_EgressId",
            table: "SessionRecordings",
            column: "EgressId",
            unique: true,
            filter: "\"EgressId\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_SessionRecordings_Status_Open",
            table: "SessionRecordings",
            column: "Status",
            filter: "\"Status\" IN (0, 1)");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "SessionRecordings");
    }
}
