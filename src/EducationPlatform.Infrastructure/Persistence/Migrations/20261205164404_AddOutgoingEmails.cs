using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPlatform.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261205164404_AddOutgoingEmails : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "OutgoingEmails",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Template = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                ToAddress = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                ToName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Language = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                ModelJson = table.Column<string>(type: "jsonb", nullable: true),
                UnsubscribeUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                Status = table.Column<int>(type: "integer", nullable: false),
                Attempts = table.Column<int>(type: "integer", nullable: false),
                NextAttemptAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LockedUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                LastAttemptAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                LastError = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                SentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OutgoingEmails", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_OutgoingEmails_LastAttemptAt",
            table: "OutgoingEmails",
            column: "LastAttemptAt");

        migrationBuilder.CreateIndex(
            name: "IX_OutgoingEmails_Status_LockedUntil",
            table: "OutgoingEmails",
            columns: new[] { "Status", "LockedUntil" },
            filter: "\"Status\" = 2");

        migrationBuilder.CreateIndex(
            name: "IX_OutgoingEmails_Status_NextAttemptAt",
            table: "OutgoingEmails",
            columns: new[] { "Status", "NextAttemptAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "OutgoingEmails");
    }
}
