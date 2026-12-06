using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPlatform.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261206202451_AddClassroomMessageSharedMaterial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "SharedMaterialId",
            table: "ClassroomMessages",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_ClassroomMessages_SharedMaterialId",
            table: "ClassroomMessages",
            column: "SharedMaterialId");

        migrationBuilder.AddForeignKey(
            name: "FK_ClassroomMessages_CourseMaterials_SharedMaterialId",
            table: "ClassroomMessages",
            column: "SharedMaterialId",
            principalTable: "CourseMaterials",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ClassroomMessages_CourseMaterials_SharedMaterialId",
            table: "ClassroomMessages");

        migrationBuilder.DropIndex(
            name: "IX_ClassroomMessages_SharedMaterialId",
            table: "ClassroomMessages");

        migrationBuilder.DropColumn(
            name: "SharedMaterialId",
            table: "ClassroomMessages");
    }
}
