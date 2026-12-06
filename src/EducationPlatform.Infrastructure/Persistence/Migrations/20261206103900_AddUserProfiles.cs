using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPlatform.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261206103900_AddUserProfiles : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "AvatarKey",
            table: "AspNetUsers",
            type: "varchar(200)",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "AvatarScanStatus",
            table: "AspNetUsers",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Bio",
            table: "AspNetUsers",
            type: "varchar(500)",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "CreatedAt",
            table: "AspNetUsers",
            type: "timestamp with time zone",
            nullable: false,
            defaultValueSql: "now()");

        // 014 research R9: existing users get the migration time; new users always get CreatedAt from
        // TimeProvider, so the default goes again.
        migrationBuilder.Sql("ALTER TABLE \"AspNetUsers\" ALTER COLUMN \"CreatedAt\" DROP DEFAULT;");

        migrationBuilder.AddColumn<string>(
            name: "PendingAvatarKey",
            table: "AspNetUsers",
            type: "varchar(200)",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PreferredLanguage",
            table: "AspNetUsers",
            type: "varchar(2)",
            nullable: true);

        migrationBuilder.AddCheckConstraint(
            name: "CK_AspNetUsers_AvatarScanStatus",
            table: "AspNetUsers",
            sql: "\"AvatarScanStatus\" IS NULL OR \"AvatarScanStatus\" IN (1, 2, 3)");

        migrationBuilder.AddCheckConstraint(
            name: "CK_AspNetUsers_PreferredLanguage",
            table: "AspNetUsers",
            sql: "\"PreferredLanguage\" IS NULL OR \"PreferredLanguage\" IN ('en', 'ro', 'ru')");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_AspNetUsers_AvatarScanStatus",
            table: "AspNetUsers");

        migrationBuilder.DropCheckConstraint(
            name: "CK_AspNetUsers_PreferredLanguage",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "AvatarKey",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "AvatarScanStatus",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "Bio",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "CreatedAt",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "PendingAvatarKey",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "PreferredLanguage",
            table: "AspNetUsers");
    }
}
