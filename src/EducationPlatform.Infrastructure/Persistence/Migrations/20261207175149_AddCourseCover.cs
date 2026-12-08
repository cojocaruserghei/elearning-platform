using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPlatform.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261207175149_AddCourseCover : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "CoverId",
            table: "Courses",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "CoverUploadStatus",
            table: "Courses",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "PendingCoverCropHeight",
            table: "Courses",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "PendingCoverCropWidth",
            table: "Courses",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "PendingCoverCropX",
            table: "Courses",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "PendingCoverCropY",
            table: "Courses",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "PendingCoverUploadId",
            table: "Courses",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<uint>(
            name: "xmin",
            table: "Courses",
            type: "xid",
            rowVersion: true,
            nullable: false,
            defaultValue: 0u);

        migrationBuilder.CreateIndex(
            name: "IX_Courses_PendingCoverUploadId",
            table: "Courses",
            column: "PendingCoverUploadId",
            filter: "\"PendingCoverUploadId\" IS NOT NULL");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Courses_CoverUploadStatus",
            table: "Courses",
            sql: "\"CoverUploadStatus\" IS NULL OR \"CoverUploadStatus\" IN (1, 2)");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Courses_PendingCoverUploadId",
            table: "Courses");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Courses_CoverUploadStatus",
            table: "Courses");

        migrationBuilder.DropColumn(
            name: "CoverId",
            table: "Courses");

        migrationBuilder.DropColumn(
            name: "CoverUploadStatus",
            table: "Courses");

        migrationBuilder.DropColumn(
            name: "PendingCoverCropHeight",
            table: "Courses");

        migrationBuilder.DropColumn(
            name: "PendingCoverCropWidth",
            table: "Courses");

        migrationBuilder.DropColumn(
            name: "PendingCoverCropX",
            table: "Courses");

        migrationBuilder.DropColumn(
            name: "PendingCoverCropY",
            table: "Courses");

        migrationBuilder.DropColumn(
            name: "PendingCoverUploadId",
            table: "Courses");

        migrationBuilder.DropColumn(
            name: "xmin",
            table: "Courses");
    }
}
