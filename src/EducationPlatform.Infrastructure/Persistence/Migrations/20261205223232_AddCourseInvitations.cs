using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPlatform.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261205223232_AddCourseInvitations : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "CourseInvitations",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CourseId = table.Column<Guid>(type: "uuid", nullable: false),
                InvitedByTeacherId = table.Column<Guid>(type: "uuid", nullable: false),
                StudentId = table.Column<Guid>(type: "uuid", nullable: true),
                Email = table.Column<string>(type: "varchar(256)", nullable: true),
                TokenHash = table.Column<string>(type: "char(64)", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                RespondedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CourseInvitations", x => x.Id);
                table.CheckConstraint("CK_CourseInvitations_Target", "(\"StudentId\" IS NULL) <> (\"Email\" IS NULL)");
                table.ForeignKey(
                    name: "FK_CourseInvitations_AspNetUsers_InvitedByTeacherId",
                    column: x => x.InvitedByTeacherId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_CourseInvitations_AspNetUsers_StudentId",
                    column: x => x.StudentId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_CourseInvitations_Courses_CourseId",
                    column: x => x.CourseId,
                    principalTable: "Courses",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_CourseInvitations_CourseId_CreatedAt",
            table: "CourseInvitations",
            columns: new[] { "CourseId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_CourseInvitations_CourseId_Email_Pending",
            table: "CourseInvitations",
            columns: new[] { "CourseId", "Email" },
            unique: true,
            filter: "\"Status\" = 1 AND \"Email\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_CourseInvitations_CourseId_StudentId_Pending",
            table: "CourseInvitations",
            columns: new[] { "CourseId", "StudentId" },
            unique: true,
            filter: "\"Status\" = 1 AND \"StudentId\" IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_CourseInvitations_Email_Status",
            table: "CourseInvitations",
            columns: new[] { "Email", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_CourseInvitations_InvitedByTeacherId",
            table: "CourseInvitations",
            column: "InvitedByTeacherId");

        migrationBuilder.CreateIndex(
            name: "IX_CourseInvitations_StudentId_Status",
            table: "CourseInvitations",
            columns: new[] { "StudentId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_CourseInvitations_TokenHash",
            table: "CourseInvitations",
            column: "TokenHash",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CourseInvitations");
    }
}
