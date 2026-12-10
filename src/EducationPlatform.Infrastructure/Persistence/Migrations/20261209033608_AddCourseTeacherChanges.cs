using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPlatform.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261209033608_AddCourseTeacherChanges : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "CourseTeacherChanges",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CourseId = table.Column<Guid>(type: "uuid", nullable: false),
                ChangedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                PreviousTeacherId = table.Column<Guid>(type: "uuid", nullable: false),
                NewTeacherId = table.Column<Guid>(type: "uuid", nullable: false),
                ChangedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CourseTeacherChanges", x => x.Id);
                table.ForeignKey(
                    name: "FK_CourseTeacherChanges_Courses_CourseId",
                    column: x => x.CourseId,
                    principalTable: "Courses",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_CourseTeacherChanges_CourseId_ChangedAt",
            table: "CourseTeacherChanges",
            columns: new[] { "CourseId", "ChangedAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CourseTeacherChanges");
    }
}
