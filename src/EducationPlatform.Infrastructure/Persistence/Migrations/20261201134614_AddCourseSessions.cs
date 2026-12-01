using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPlatform.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261201134614_AddCourseSessions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "CourseId1",
            table: "Enrollments",
            type: "uuid",
            nullable: false,
            defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

        migrationBuilder.CreateTable(
            name: "CourseSessions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CourseId = table.Column<Guid>(type: "uuid", nullable: false),
                Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                StartsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                EndsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CourseSessions", x => x.Id);
                table.ForeignKey(
                    name: "FK_CourseSessions_Courses_CourseId",
                    column: x => x.CourseId,
                    principalTable: "Courses",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Enrollments_CourseId1",
            table: "Enrollments",
            column: "CourseId1");

        migrationBuilder.CreateIndex(
            name: "IX_CourseSessions_CourseId",
            table: "CourseSessions",
            column: "CourseId");

        migrationBuilder.CreateIndex(
            name: "IX_CourseSessions_StartsAt",
            table: "CourseSessions",
            column: "StartsAt");

        migrationBuilder.AddForeignKey(
            name: "FK_Enrollments_Courses_CourseId1",
            table: "Enrollments",
            column: "CourseId1",
            principalTable: "Courses",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Enrollments_Courses_CourseId1",
            table: "Enrollments");

        migrationBuilder.DropTable(
            name: "CourseSessions");

        migrationBuilder.DropIndex(
            name: "IX_Enrollments_CourseId1",
            table: "Enrollments");

        migrationBuilder.DropColumn(
            name: "CourseId1",
            table: "Enrollments");
    }
}
