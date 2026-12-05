using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPlatform.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261205150647_AddCourseSessionCatalogIndex : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_CourseSessions_CourseId",
            table: "CourseSessions");

        migrationBuilder.CreateIndex(
            name: "IX_CourseSessions_CourseId_Status_StartsAt",
            table: "CourseSessions",
            columns: new[] { "CourseId", "Status", "StartsAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_CourseSessions_CourseId_Status_StartsAt",
            table: "CourseSessions");

        migrationBuilder.CreateIndex(
            name: "IX_CourseSessions_CourseId",
            table: "CourseSessions",
            column: "CourseId");
    }
}
