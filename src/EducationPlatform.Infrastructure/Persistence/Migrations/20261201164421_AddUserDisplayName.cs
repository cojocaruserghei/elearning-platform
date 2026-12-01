using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EducationPlatform.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261201164421_AddUserDisplayName : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "DisplayName",
            table: "AspNetUsers",
            type: "text",
            nullable: true);

        migrationBuilder.Sql("""
                             UPDATE "AspNetUsers"
                             SET "DisplayName" = COALESCE(
                                 NULLIF(BTRIM("Email"), ''),
                                 NULLIF(BTRIM("UserName"), ''),
                                 'Student'
                             );
                             """);

        migrationBuilder.AlterColumn<string>(
            name: "DisplayName",
            table: "AspNetUsers",
            type: "text",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "DisplayName",
            table: "AspNetUsers");
    }
}
