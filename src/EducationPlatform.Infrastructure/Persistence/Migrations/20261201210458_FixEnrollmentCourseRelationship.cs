using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPlatform.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261201210458_FixEnrollmentCourseRelationship : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Enrollments_Courses_CourseId1",
            table: "Enrollments");

        migrationBuilder.DropIndex(
            name: "IX_Enrollments_CourseId1",
            table: "Enrollments");

        migrationBuilder.DropColumn(
            name: "CourseId1",
            table: "Enrollments");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "CourseId1",
            table: "Enrollments",
            type: "uuid",
            nullable: false,
            defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

        migrationBuilder.CreateIndex(
            name: "IX_Enrollments_CourseId1",
            table: "Enrollments",
            column: "CourseId1");

        migrationBuilder.AddForeignKey(
            name: "FK_Enrollments_Courses_CourseId1",
            table: "Enrollments",
            column: "CourseId1",
            principalTable: "Courses",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }
}
