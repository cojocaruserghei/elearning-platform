using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPlatform.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261206010628_AddCourseMaterialsAndFaq : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "CourseFaqItems",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CourseId = table.Column<Guid>(type: "uuid", nullable: false),
                Question = table.Column<string>(type: "varchar(300)", nullable: false),
                Answer = table.Column<string>(type: "varchar(4000)", nullable: false),
                SortOrder = table.Column<int>(type: "integer", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CourseFaqItems", x => x.Id);
                table.ForeignKey(
                    name: "FK_CourseFaqItems_Courses_CourseId",
                    column: x => x.CourseId,
                    principalTable: "Courses",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "CourseMaterials",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                CourseId = table.Column<Guid>(type: "uuid", nullable: false),
                Title = table.Column<string>(type: "varchar(200)", nullable: true),
                Description = table.Column<string>(type: "varchar(1000)", nullable: true),
                FileName = table.Column<string>(type: "varchar(255)", nullable: false),
                ContentType = table.Column<string>(type: "varchar(200)", nullable: false),
                SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                StorageKey = table.Column<string>(type: "varchar(300)", nullable: false),
                ScanStatus = table.Column<int>(type: "integer", nullable: false),
                UploadedById = table.Column<Guid>(type: "uuid", nullable: false),
                UploadedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ScannedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CourseMaterials", x => x.Id);
                table.CheckConstraint("CK_CourseMaterials_SizeBytes", "\"SizeBytes\" > 0");
                table.ForeignKey(
                    name: "FK_CourseMaterials_AspNetUsers_UploadedById",
                    column: x => x.UploadedById,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_CourseMaterials_Courses_CourseId",
                    column: x => x.CourseId,
                    principalTable: "Courses",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_CourseFaqItems_CourseId_SortOrder",
            table: "CourseFaqItems",
            columns: new[] { "CourseId", "SortOrder" });

        migrationBuilder.CreateIndex(
            name: "IX_CourseMaterials_CourseId_UploadedAt",
            table: "CourseMaterials",
            columns: new[] { "CourseId", "UploadedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_CourseMaterials_ScanStatus_UploadedAt_Pending",
            table: "CourseMaterials",
            columns: new[] { "ScanStatus", "UploadedAt" },
            filter: "\"ScanStatus\" = 1");

        migrationBuilder.CreateIndex(
            name: "IX_CourseMaterials_StorageKey",
            table: "CourseMaterials",
            column: "StorageKey",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_CourseMaterials_UploadedById",
            table: "CourseMaterials",
            column: "UploadedById");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CourseFaqItems");

        migrationBuilder.DropTable(
            name: "CourseMaterials");
    }
}
